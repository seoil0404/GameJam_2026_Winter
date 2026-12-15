using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class Map1FloorRenderer : MonoBehaviour
{
    [SerializeField] private Transform floor;

    private readonly List<Batch> batches = new();
    private bool ready;
    private bool runtime;
    private readonly HashSet<Camera> editorCameras = new();
    private const float LowDetailDistance = 12f;
    private const float BatchSize = 7f;
    private readonly Dictionary<Mesh, Mesh> lowDetailMeshes = new();

    private sealed class Batch
    {
        public Mesh Mesh;
        public RenderParams Parameters;
        public readonly List<MeshRenderer> Renderers = new();
        public Instance[] Instances;
        public Mesh LowDetailMesh;
        public Instance[] LowDetailInstances;
        public Matrix4x4[] Previous;
    }

    private struct Instance
    {
        public Matrix4x4 objectToWorld;
        public Matrix4x4 prevObjectToWorld;
    }

    private void OnEnable()
    {
        if (!floor || floor.childCount == 0 || !SystemInfo.supportsInstancing) return;
        runtime = Application.IsPlaying(gameObject);

        var baseMesh = floor.GetChild(0).Find("Structural Base")?.GetComponent<MeshFilter>()?.sharedMesh;
        var groups = new Dictionary<(Mesh, Material, int, uint, ShadowCastingMode, bool, Vector2Int), Batch>();
        foreach (var renderer in floor.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            var material = renderer.sharedMaterial;
            if (!mesh || mesh.subMeshCount != 1 || !material || !material.enableInstancing ||
                !material.shader.isSupported || renderer.HasPropertyBlock() || renderer.forceRenderingOff)
                continue;

            var local = floor.InverseTransformPoint(renderer.bounds.center);
            var cell = new Vector2Int(Mathf.FloorToInt(local.x / BatchSize), Mathf.FloorToInt(local.z / BatchSize));
            var key = (mesh, material, renderer.gameObject.layer, renderer.renderingLayerMask,
                renderer.shadowCastingMode, renderer.receiveShadows, cell);
            if (!groups.TryGetValue(key, out var batch))
            {
                batch = new Batch
                {
                    Mesh = mesh,
                    Parameters = new RenderParams(material)
                    {
                        layer = key.Item3,
                        renderingLayerMask = key.Item4,
                        shadowCastingMode = key.Item5,
                        receiveShadows = key.Item6,
                        motionVectorMode = MotionVectorGenerationMode.Object,
                        lightProbeUsage = renderer.lightProbeUsage == LightProbeUsage.Off ? LightProbeUsage.Off : LightProbeUsage.BlendProbes
                    }
                };
                groups.Add(key, batch);
            }

            batch.Renderers.Add(renderer);
        }

        foreach (var batch in groups.Values)
        {
            bool deck = baseMesh && batch.Renderers[0].transform.parent == floor;
            if ((!deck && batch.Renderers.Count < 2) || batch.Renderers.Count > 511) continue;
            batch.Instances = new Instance[batch.Renderers.Count];
            if (deck)
            {
                if (!lowDetailMeshes.TryGetValue(batch.Mesh, out batch.LowDetailMesh))
                {
                    batch.LowDetailMesh = CreateLowDetailMesh(batch.Mesh, baseMesh);
                    lowDetailMeshes.Add(batch.Mesh, batch.LowDetailMesh);
                }
                batch.LowDetailInstances = new Instance[batch.Renderers.Count];
            }
            batch.Previous = new Matrix4x4[batch.Renderers.Count];
            for (int i = 0; i < batch.Renderers.Count; i++)
            {
                batch.Previous[i] = batch.Renderers[i].localToWorldMatrix;
                if (runtime) batch.Renderers[i].forceRenderingOff = true;
            }
            batches.Add(batch);
        }

        ready = batches.Count > 0;
        if (ready && !runtime)
        {
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
        }
    }

    private static Mesh CreateLowDetailMesh(Mesh deck, Mesh box)
    {
        var mesh = Instantiate(box);
        mesh.name = deck.name + " (distance LOD)";
        var vertices = mesh.vertices;
        var bounds = deck.bounds;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = bounds.center + Vector3.Scale(bounds.size, vertices[i]);
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        return mesh;
    }

    private void LateUpdate()
    {
        if (ready && runtime) Draw(Camera.main, null);
    }

    private void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (!ready || !camera ||
            (camera.cameraType != CameraType.SceneView && camera.cameraType != CameraType.Game))
            return;

        if (camera.cameraType != CameraType.SceneView && camera.gameObject.scene != gameObject.scene)
            return;

#if UNITY_EDITOR
        if (!UnityEditor.SceneManagement.StageUtility.IsGameObjectRenderedByCamera(gameObject, camera))
            return;
#endif

        if (!editorCameras.Add(camera)) return;
        HideRenderers(true);
        Draw(camera, camera);
    }

    private void EndCamera(ScriptableRenderContext context, Camera camera)
    {
        if (!editorCameras.Remove(camera) || editorCameras.Count > 0) return;
        HideRenderers(false);
        editorCameras.Clear();
    }

    private void Draw(Camera camera, Camera target)
    {
        try
        {
            foreach (var batch in batches)
            {
                int count = 0;
                int lowCount = 0;
                for (int i = 0; i < batch.Renderers.Count; i++)
                {
                    var renderer = batch.Renderers[i];
                    if (!renderer) continue;
                    var current = renderer.localToWorldMatrix;
                    if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    {
                        var instance = new Instance
                        {
                            objectToWorld = current,
                            prevObjectToWorld = batch.Previous[i]
                        };
                        var center = current.MultiplyPoint3x4(batch.Mesh.bounds.center);
                        if (batch.LowDetailMesh && camera && (center - camera.transform.position).sqrMagnitude > LowDetailDistance * LowDetailDistance)
                            batch.LowDetailInstances[lowCount++] = instance;
                        else
                            batch.Instances[count++] = instance;
                    }
                    batch.Previous[i] = current;
                }

                var parameters = batch.Parameters;
                parameters.camera = target;
                if (count > 0)
                    Graphics.RenderMeshInstanced(parameters, batch.Mesh, 0, batch.Instances, count);
                if (lowCount > 0)
                    Graphics.RenderMeshInstanced(parameters, batch.LowDetailMesh, 0, batch.LowDetailInstances, lowCount);
            }
        }
        catch (InvalidOperationException exception)
        {
            RestoreRenderers();
            Debug.LogWarning($"Map1 resumed individual rendering: {exception.Message}", this);
        }
    }

    private void OnDisable() => RestoreRenderers();

    private void RestoreRenderers()
    {
        ready = false;
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        if (runtime || editorCameras.Count > 0) HideRenderers(false);
        editorCameras.Clear();
        foreach (var mesh in lowDetailMeshes.Values)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
        lowDetailMeshes.Clear();
        batches.Clear();
    }

    private void HideRenderers(bool hide)
    {
        foreach (var batch in batches)
            foreach (var renderer in batch.Renderers)
                if (renderer) renderer.forceRenderingOff = hide;
    }
}
