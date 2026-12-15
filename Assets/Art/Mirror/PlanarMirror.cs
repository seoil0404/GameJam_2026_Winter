using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PlanarMirror : MonoBehaviour
{
    [SerializeField] private MeshRenderer faceA;
    [SerializeField] private MeshRenderer faceB;
    [SerializeField, Range(1, MaxBounces)] private int reflectionBounces = 2;
    [SerializeField, Range(0.25f, 2f)] private float resolutionScale = 1f;

    private const int MaxBounces = 5;
    private const int SecondaryPassBudget = 20;
    [NoAutoStaticsCleanup] private static readonly List<PlanarMirror> Mirrors = new();
    private static readonly int ReflectionTexture = Shader.PropertyToID("_PlanarReflection");
    private static readonly int ReflectionMatrix = Shader.PropertyToID("_PlanarViewProjection");
    private static readonly int ReflectionValid = Shader.PropertyToID("_PlanarValid");
    private readonly Dictionary<Camera, ReflectionPass[]> cameraPasses = new();
    private readonly List<Camera> expiredCameras = new();
    private MaterialPropertyBlock properties;
    private Binding binding;

    private readonly struct Binding
    {
        public readonly MeshRenderer Face;
        public readonly RenderTexture Texture;
        public readonly Matrix4x4 ViewProjection;

        public Binding(MeshRenderer face, RenderTexture texture, Matrix4x4 viewProjection)
        {
            Face = face;
            Texture = texture;
            ViewProjection = viewProjection;
        }
    }

    private sealed class ReflectionPass
    {
        public Camera Camera;
        public RenderTexture Texture;
        public readonly List<(PlanarMirror Mirror, Binding Previous)> SavedBindings = new();
    }

    private void OnEnable()
    {
        if (Mirrors.Count == 0)
            RenderPipelineManager.beginCameraRendering += RenderMirrors;
        Mirrors.Add(this);
    }

    private void OnDisable()
    {
        Mirrors.Remove(this);
        if (Mirrors.Count == 0)
            RenderPipelineManager.beginCameraRendering -= RenderMirrors;
        ApplyBinding(default);
        foreach (ReflectionPass[] passes in cameraPasses.Values)
            ReleasePasses(passes);
        cameraPasses.Clear();
    }

    private static void RenderMirrors(ScriptableRenderContext context, Camera source)
    {
        if (source.stereoEnabled ||
            (source.cameraType != CameraType.Game && source.cameraType != CameraType.SceneView))
            return;

        Matrix4x4 projection = source.projectionMatrix;
        int budget = SecondaryPassBudget;
        Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(source);
        foreach (PlanarMirror mirror in Mirrors)
        {
            int bounces = Mathf.Clamp(mirror.reflectionBounces, 1, MaxBounces);
            mirror.RemoveExpiredCameras();
            mirror.RenderReflection(source, source, frustum, projection, 0, bounces, ref budget);
        }
    }

    private void RenderReflection(Camera viewCamera, Camera source, Plane[] frustum, Matrix4x4 projection,
        int depth, int remaining, ref int budget)
    {
        if (!faceA || !faceB)
        {
            ApplyBinding(default);
            return;
        }

        Vector3 forward = transform.forward;
        Vector3 eye = source.transform.position;
        bool front = Vector3.Dot(eye - transform.position, forward) < 0f;
        MeshRenderer face = front ? faceA : faceB;
        Vector3 normal = front ? -forward : forward;
        Vector3 point = face.bounds.center;
        if (!face.enabled || (source.cullingMask & (1 << face.gameObject.layer)) == 0 ||
            Vector3.Dot(eye - point, normal) <= .01f ||
            !GeometryUtility.TestPlanesAABB(frustum, face.bounds))
        {
            ApplyBinding(default);
            return;
        }

        if (!cameraPasses.TryGetValue(viewCamera, out ReflectionPass[] passes))
        {
            passes = new ReflectionPass[MaxBounces];
            cameraPasses.Add(viewCamera, passes);
        }
        ReflectionPass pass = passes[depth] ??= new ReflectionPass();
        PrepareCamera(pass, viewCamera, source, projection);
        Camera reflectionCamera = pass.Camera;
        var request = new UniversalRenderPipeline.SingleCameraRequest { destination = pass.Texture };
        if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request))
        {
            ApplyBinding(default);
            return;
        }
        if (depth > 0)
            budget--;

        float distance = -Vector3.Dot(normal, point);
        Matrix4x4 horizontalFlip = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
        Matrix4x4 reflectedView = horizontalFlip * source.worldToCameraMatrix * ReflectionTransform(normal, distance);
        Vector3 reflectedEye = eye - 2f * (Vector3.Dot(normal, eye) + distance) * normal;
        reflectionCamera.transform.SetPositionAndRotation(reflectedEye, Quaternion.LookRotation(
            Vector3.Reflect(source.transform.forward, normal), Vector3.Reflect(source.transform.up, normal)));
        reflectionCamera.worldToCameraMatrix = reflectedView;

        Vector3 cameraPoint = reflectedView.MultiplyPoint(point + normal * .005f);
        Vector3 cameraNormal = reflectedView.MultiplyVector(normal).normalized;
        reflectionCamera.projectionMatrix = reflectionCamera.CalculateObliqueMatrix(new Vector4(
            cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPoint, cameraNormal)));

        Plane[] reflectedFrustum = remaining > 1 ? GeometryUtility.CalculateFrustumPlanes(reflectionCamera) : null;
        try
        {
            foreach (PlanarMirror other in Mirrors)
            {
                pass.SavedBindings.Add((other, other.binding));
                if (other != this && remaining > 1 && budget > 0)
                    other.RenderReflection(viewCamera, reflectionCamera, reflectedFrustum, projection, depth + 1, remaining - 1, ref budget);
                else
                    other.ApplyBinding(default);
            }
            RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
        }
        finally
        {
            foreach (var (mirror, previous) in pass.SavedBindings)
                mirror.ApplyBinding(previous);
            pass.SavedBindings.Clear();
        }

        Matrix4x4 viewProjection = GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true) * reflectedView;
        ApplyBinding(new Binding(face, pass.Texture, viewProjection));
    }

    private void PrepareCamera(ReflectionPass pass, Camera viewCamera, Camera source, Matrix4x4 projection)
    {
        if (!pass.Camera)
        {
            var cameraObject = new GameObject("Planar Mirror Camera") { hideFlags = HideFlags.HideAndDontSave };
            pass.Camera = cameraObject.AddComponent<Camera>();
            pass.Camera.enabled = false;
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
        }

        int width = Mathf.Max(1, Mathf.RoundToInt(viewCamera.pixelWidth * resolutionScale));
        int height = Mathf.Max(1, Mathf.RoundToInt(viewCamera.pixelHeight * resolutionScale));
        if (!pass.Texture || !pass.Texture.IsCreated() || pass.Texture.width != width || pass.Texture.height != height)
        {
            ReleaseTexture(pass);
            pass.Texture = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "Planar Mirror Reflection",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            pass.Texture.Create();
        }

        Camera reflectionCamera = pass.Camera;
        reflectionCamera.CopyFrom(source);
        reflectionCamera.enabled = false;
        reflectionCamera.cameraType = CameraType.Reflection;
        reflectionCamera.targetTexture = pass.Texture;
        reflectionCamera.rect = new Rect(0f, 0f, 1f, 1f);
        reflectionCamera.projectionMatrix = projection;
        reflectionCamera.ResetCullingMatrix();
        reflectionCamera.allowMSAA = false;
        reflectionCamera.useOcclusionCulling = false;
    }

    private static Matrix4x4 ReflectionTransform(Vector3 normal, float distance)
    {
        Matrix4x4 matrix = Matrix4x4.identity;
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
                matrix[row, column] -= 2f * normal[row] * normal[column];
            matrix[row, 3] = -2f * distance * normal[row];
        }
        return matrix;
    }

    private void ApplyBinding(Binding next)
    {
        if (!next.Face || !next.Texture || !next.Texture.IsCreated())
            next = default;

        if (binding.Face && binding.Face != next.Face)
        {
            binding.Face.GetPropertyBlock(properties);
            properties.SetTexture(ReflectionTexture, Texture2D.blackTexture);
            properties.SetFloat(ReflectionValid, 0f);
            binding.Face.SetPropertyBlock(properties);
        }
        binding = next;
        if (next.Face)
        {
            properties ??= new MaterialPropertyBlock();
            next.Face.GetPropertyBlock(properties);
            properties.SetTexture(ReflectionTexture, next.Texture);
            properties.SetMatrix(ReflectionMatrix, next.ViewProjection);
            properties.SetFloat(ReflectionValid, 1f);
            next.Face.SetPropertyBlock(properties);
        }
    }

    private void RemoveExpiredCameras()
    {
        foreach (Camera camera in cameraPasses.Keys)
        {
            if (!camera)
                expiredCameras.Add(camera);
        }
        foreach (Camera camera in expiredCameras)
        {
            ReleasePasses(cameraPasses[camera]);
            cameraPasses.Remove(camera);
        }
        expiredCameras.Clear();
    }

    private void ReleasePasses(ReflectionPass[] passes)
    {
        foreach (ReflectionPass pass in passes)
        {
            if (pass == null)
                continue;
            ReleaseTexture(pass);
            if (pass.Camera)
                Dispose(pass.Camera.gameObject);
        }
    }

    private void ReleaseTexture(ReflectionPass pass)
    {
        if (pass.Texture)
        {
            if (binding.Texture == pass.Texture)
                ApplyBinding(default);
            if (pass.Camera)
                pass.Camera.targetTexture = null;
            pass.Texture.Release();
            Dispose(pass.Texture);
            pass.Texture = null;
        }
    }

    private static void Dispose(Object resource)
    {
        if (Application.isPlaying)
            Destroy(resource);
        else
            DestroyImmediate(resource);
    }
}
