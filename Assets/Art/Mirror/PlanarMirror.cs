using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class PlanarMirror : PlanarMirrorRenderer {
	[SerializeField] private MeshRenderer faceA;
	[SerializeField] private MeshRenderer faceB;

	protected override MeshRenderer SelectFace(bool front) {
		return faceA && faceB ? (front ? faceA : faceB) : null;
	}
}

public abstract class PlanarMirrorRenderer : MonoBehaviour {
	[SerializeField, Range(1, MaxBounces)] private int reflectionBounces = 2;
	[SerializeField, Range(0.25f, 2f)] private float resolutionScale = 1f;
	[SerializeField] private bool occlusionTest = true;
	[SerializeField] private LayerMask occluders = ~0;

	private const int MaxBounces = 5;
	private const int SecondaryPassBudget = 20;
	private const int TextureStep = 32;
	private const int OcclusionGrid = 5;
	private const int OcclusionEdgeSamples = 24;
	private const float OcclusionSurfaceOffset = .02f;
	[NoAutoStaticsCleanup] private static readonly List<PlanarMirrorRenderer> Mirrors = new();
	private static bool _isRenderingMirrors;
	[NoAutoStaticsCleanup] private static readonly RaycastHit[] OcclusionHits = new RaycastHit[16];
	[NoAutoStaticsCleanup] private static readonly Vector2[] OcclusionSamples = CreateOcclusionSamples();
	private static readonly int ReflectionTexture = Shader.PropertyToID("_PlanarReflection");
	private static readonly int ReflectionMatrix = Shader.PropertyToID("_PlanarViewProjection");
	private static readonly int ReflectionValid = Shader.PropertyToID("_PlanarValid");
	private readonly Dictionary<Camera, ReflectionPass[]> cameraPasses = new();
	private readonly List<Camera> expiredCameras = new();
	private MaterialPropertyBlock properties;
	private Binding binding;

	private readonly struct Binding {
		public readonly MeshRenderer Face;
		public readonly RenderTexture Texture;
		public readonly Matrix4x4 ViewProjection;

		public Binding(MeshRenderer face, RenderTexture texture, Matrix4x4 viewProjection) {
			Face = face;
			Texture = texture;
			ViewProjection = viewProjection;
		}
	}

	private sealed class ReflectionPass {
		public Camera Camera;
		public RenderTexture Texture;
		public readonly List<(PlanarMirrorRenderer Mirror, Binding Previous)> SavedBindings = new();
	}

	protected abstract MeshRenderer SelectFace(bool front);
	protected virtual bool UseReflectionMipmaps => false;

	protected void OnEnable() {
		if (Mirrors.Count == 0)
			RenderPipelineManager.beginCameraRendering += RenderMirrors;
		Mirrors.Add(this);
	}

	protected void OnDisable() {
		Mirrors.Remove(this);
		if (Mirrors.Count == 0)
			RenderPipelineManager.beginCameraRendering -= RenderMirrors;
		ApplyBinding(default);
		foreach (ReflectionPass[] passes in cameraPasses.Values)
			ReleasePasses(passes);
		cameraPasses.Clear();
	}

	private static void RenderMirrors(ScriptableRenderContext context, Camera source) {
		if (_isRenderingMirrors || source.stereoEnabled ||
			(source.cameraType != CameraType.Game && source.cameraType != CameraType.SceneView))
			return;

		_isRenderingMirrors = true;
		try {
			Matrix4x4 projection = source.projectionMatrix;
			int budget = SecondaryPassBudget;
			Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(source);
			foreach (PlanarMirrorRenderer mirror in Mirrors) {
				int bounces = Mathf.Clamp(mirror.reflectionBounces, 1, MaxBounces);
				mirror.RemoveExpiredCameras();
				mirror.RenderReflection(source, source, frustum, projection, null, 0, bounces, ref budget);
			}
		}
		finally {
			_isRenderingMirrors = false;
		}
	}

	private void RenderReflection(Camera viewCamera, Camera source, Plane[] frustum, Matrix4x4 projection,
		Plane? parentPlane, int depth, int remaining, ref int budget) {
		Vector3 forward = transform.forward;
		Vector3 eye = source.transform.position;
		bool front = Vector3.Dot(eye - transform.position, forward) < 0f;
		MeshRenderer face = SelectFace(front);
		if (!face) {
			ApplyBinding(default);
			return;
		}
		Vector3 normal = front ? -forward : forward;
		Vector3 point = face.bounds.center;
		if (!face.enabled || (source.cullingMask & (1 << face.gameObject.layer)) == 0 ||
			Vector3.Dot(eye - point, normal) <= .01f ||
			!GeometryUtility.TestPlanesAABB(frustum, face.bounds) ||
			(occlusionTest && IsOccluded(face, eye, normal, parentPlane))) {
			ApplyBinding(default);
			return;
		}

		float distance = -Vector3.Dot(normal, point);
		Matrix4x4 horizontalFlip = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
		Matrix4x4 reflectedView = horizontalFlip * source.worldToCameraMatrix * ReflectionTransform(normal, distance);
		if (!TryGetViewportRect(face, projection * reflectedView, out Rect viewport)) {
			ApplyBinding(default);
			return;
		}

		if (!cameraPasses.TryGetValue(viewCamera, out ReflectionPass[] passes)) {
			passes = new ReflectionPass[MaxBounces];
			cameraPasses.Add(viewCamera, passes);
		}
		ReflectionPass pass = passes[depth] ??= new ReflectionPass();
		Matrix4x4 crop = PrepareCamera(pass, viewCamera, source, projection, viewport);
		Camera reflectionCamera = pass.Camera;
		var request = new RenderPipeline.StandardRequest { destination = pass.Texture };
		if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request)) {
			Debug.LogWarning("HDRP does not support the planar mirror render request.", this);
			ApplyBinding(default);
			return;
		}
		if (depth > 0)
			budget--;

		Vector3 reflectedEye = eye - 2f * (Vector3.Dot(normal, eye) + distance) * normal;
		reflectionCamera.transform.SetPositionAndRotation(reflectedEye, Quaternion.LookRotation(
			Vector3.Reflect(source.transform.forward, normal), Vector3.Reflect(source.transform.up, normal)));
		reflectionCamera.worldToCameraMatrix = reflectedView;

		Vector3 cameraPoint = reflectedView.MultiplyPoint(point + normal * .005f);
		Vector3 cameraNormal = reflectedView.MultiplyVector(normal).normalized;
		reflectionCamera.projectionMatrix = projection;
		reflectionCamera.projectionMatrix = crop * reflectionCamera.CalculateObliqueMatrix(new Vector4(
			cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPoint, cameraNormal)));

		Plane[] reflectedFrustum = remaining > 1 ? GeometryUtility.CalculateFrustumPlanes(reflectionCamera) : null;
		var mirrorPlane = new Plane(normal, distance);
		try {
			foreach (PlanarMirrorRenderer other in Mirrors) {
				pass.SavedBindings.Add((other, other.binding));
				if (other != this && remaining > 1 && budget > 0)
					other.RenderReflection(viewCamera, reflectionCamera, reflectedFrustum, projection, mirrorPlane,
						depth + 1, remaining - 1, ref budget);
				else
					other.ApplyBinding(default);
			}
			RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
			if (pass.Texture.useMipMap)
				pass.Texture.GenerateMips();
		}
		finally {
			foreach (var (mirror, previous) in pass.SavedBindings)
				mirror.ApplyBinding(previous);
			pass.SavedBindings.Clear();
		}

		Matrix4x4 viewProjection = GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true) * reflectedView;
		ApplyBinding(new Binding(face, pass.Texture, viewProjection));
	}

	private bool IsOccluded(MeshRenderer face, Vector3 eye, Vector3 normal, Plane? parentPlane) {
		Bounds local = face.localBounds;
		Vector3 extents = local.extents;
		int thin = extents.x <= extents.y && extents.x <= extents.z ? 0 : extents.y <= extents.z ? 1 : 2;
		int axisA = (thin + 1) % 3;
		int axisB = (thin + 2) % 3;
		Matrix4x4 toWorld = face.localToWorldMatrix;

		foreach (Vector2 uv in OcclusionSamples) {
			Vector3 sample = local.center;
			sample[axisA] += extents[axisA] * uv.x;
			sample[axisB] += extents[axisB] * uv.y;
			Vector3 target = toWorld.MultiplyPoint3x4(sample) + normal * OcclusionSurfaceOffset;

			Vector3 start = eye;
			if (parentPlane.HasValue) {
				var ray = new Ray(eye, target - eye);
				if (parentPlane.Value.Raycast(ray, out float enter))
					start = ray.GetPoint(enter + OcclusionSurfaceOffset);
			}

			Vector3 delta = target - start;
			float length = delta.magnitude;
			if (length < 1e-4f)
				return false;
			int count = Physics.RaycastNonAlloc(start, delta / length, OcclusionHits, length, occluders,
				QueryTriggerInteraction.Ignore);
			bool blocked = false;
			for (int k = 0; k < count && !blocked; k++)
				blocked = BlocksSample(OcclusionHits[k].collider, target);
			if (!blocked)
				return false;
		}
		return true;
	}

	private static Vector2[] CreateOcclusionSamples() {
		var samples = new List<Vector2> { Vector2.zero };
		for (int i = 0; i <= OcclusionEdgeSamples; i++) {
			float t = i * 2f / OcclusionEdgeSamples - 1f;
			samples.Add(new Vector2(t, -1f));
			samples.Add(new Vector2(t, 1f));
			if (i > 0 && i < OcclusionEdgeSamples) {
				samples.Add(new Vector2(-1f, t));
				samples.Add(new Vector2(1f, t));
			}
		}
		for (int i = 1; i < OcclusionGrid - 1; i++) {
			for (int j = 1; j < OcclusionGrid - 1; j++) {
				var uv = new Vector2(i * 2f / (OcclusionGrid - 1) - 1f, j * 2f / (OcclusionGrid - 1) - 1f);
				if (uv != Vector2.zero)
					samples.Add(uv);
			}
		}
		return samples.ToArray();
	}

	private bool BlocksSample(Collider hit, Vector3 target) {
		if (hit.transform.IsChildOf(transform))
			return false;
		if (hit is MeshCollider { convex: false })
			return true;
		return (hit.ClosestPoint(target) - target).sqrMagnitude > 1e-6f;
	}

	private static bool TryGetViewportRect(MeshRenderer face, Matrix4x4 viewProjection, out Rect viewport) {
		Bounds local = face.localBounds;
		Matrix4x4 toClip = viewProjection * face.localToWorldMatrix;
		float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;

		for (int i = 0; i < 8; i++) {
			Vector3 corner = local.center + Vector3.Scale(local.extents, new Vector3(
				(i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
			Vector4 clip = toClip * new Vector4(corner.x, corner.y, corner.z, 1f);
			if (clip.w <= 1e-5f) {
				viewport = Rect.MinMaxRect(-1f, -1f, 1f, 1f);
				return true;
			}
			float x = clip.x / clip.w;
			float y = clip.y / clip.w;
			xMin = Mathf.Min(xMin, x);
			xMax = Mathf.Max(xMax, x);
			yMin = Mathf.Min(yMin, y);
			yMax = Mathf.Max(yMax, y);
		}

		xMin = Mathf.Max(xMin, -1f);
		yMin = Mathf.Max(yMin, -1f);
		xMax = Mathf.Min(xMax, 1f);
		yMax = Mathf.Min(yMax, 1f);
		viewport = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
		return xMax > xMin && yMax > yMin;
	}

	private Matrix4x4 PrepareCamera(ReflectionPass pass, Camera viewCamera, Camera source, Matrix4x4 projection, Rect viewport) {
		if (!pass.Camera) {
			var cameraObject = new GameObject("Planar Mirror Camera") { hideFlags = HideFlags.HideAndDontSave };
			pass.Camera = cameraObject.AddComponent<Camera>();
			pass.Camera.enabled = false;
			cameraObject.AddComponent<HDAdditionalCameraData>();
		}

		float fullWidth = Mathf.Max(1f, viewCamera.pixelWidth * resolutionScale);
		float fullHeight = Mathf.Max(1f, viewCamera.pixelHeight * resolutionScale);
		int maxWidth = Mathf.CeilToInt(fullWidth);
		int maxHeight = Mathf.CeilToInt(fullHeight);
		int neededWidth = Mathf.Clamp(Mathf.CeilToInt(viewport.width * .5f * fullWidth), 1, maxWidth);
		int neededHeight = Mathf.Clamp(Mathf.CeilToInt(viewport.height * .5f * fullHeight), 1, maxHeight);
		if (!pass.Texture || !pass.Texture.IsCreated() ||
			!TextureFits(pass.Texture.width, neededWidth, maxWidth) ||
			!TextureFits(pass.Texture.height, neededHeight, maxHeight)) {
			ReleaseTexture(pass);
			pass.Texture = new RenderTexture(AllocationSize(neededWidth, maxWidth), AllocationSize(neededHeight, maxHeight),
				24, RenderTextureFormat.DefaultHDR) {
				name = "Planar Mirror Reflection",
				hideFlags = HideFlags.HideAndDontSave,
				useMipMap = UseReflectionMipmaps,
				autoGenerateMips = false,
				filterMode = UseReflectionMipmaps ? FilterMode.Trilinear : FilterMode.Bilinear,
				wrapMode = TextureWrapMode.Clamp
			};
			pass.Texture.Create();
		}

		float cropWidth = pass.Texture.width / fullWidth * 2f;
		float cropHeight = pass.Texture.height / fullHeight * 2f;
		Vector2 center = viewport.center;
		Matrix4x4 crop = Matrix4x4.identity;
		crop.m00 = 2f / cropWidth;
		crop.m03 = -center.x * 2f / cropWidth;
		crop.m11 = 2f / cropHeight;
		crop.m13 = -center.y * 2f / cropHeight;
		Matrix4x4 croppedProjection = crop * projection;

		Camera reflectionCamera = pass.Camera;
		reflectionCamera.CopyFrom(source);
		reflectionCamera.enabled = false;
		reflectionCamera.cameraType = CameraType.Game;
		reflectionCamera.targetTexture = pass.Texture;
		reflectionCamera.rect = new Rect(0f, 0f, 1f, 1f);
		reflectionCamera.aspect = fullWidth / fullHeight;
		reflectionCamera.projectionMatrix = croppedProjection;
		reflectionCamera.ResetCullingMatrix();
		reflectionCamera.allowMSAA = false;
		reflectionCamera.useOcclusionCulling = false;

		var cameraData = reflectionCamera.GetComponent<HDAdditionalCameraData>();
		cameraData.nonObliqueProjectionGetter = _ => croppedProjection;
		cameraData.customRenderingSettings = true;
		cameraData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Postprocess] = true;
		cameraData.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Postprocess, false);
		return crop;
	}

	private static bool TextureFits(int size, int needed, int max) =>
		size >= needed && size <= max && size <= Mathf.Max(needed * 2, TextureStep * 2);

	private static int AllocationSize(int needed, int max) =>
		Mathf.Clamp(Mathf.CeilToInt(needed * 1.25f / TextureStep) * TextureStep, needed, max);

	private static Matrix4x4 ReflectionTransform(Vector3 normal, float distance) {
		Matrix4x4 matrix = Matrix4x4.identity;
		for (int row = 0; row < 3; row++) {
			for (int column = 0; column < 3; column++)
				matrix[row, column] -= 2f * normal[row] * normal[column];
			matrix[row, 3] = -2f * distance * normal[row];
		}
		return matrix;
	}

	private void ApplyBinding(Binding next) {
		if (!next.Face || !next.Texture || !next.Texture.IsCreated())
			next = default;

		if (binding.Face && binding.Face != next.Face) {
			binding.Face.GetPropertyBlock(properties);
			properties.SetTexture(ReflectionTexture, Texture2D.blackTexture);
			properties.SetFloat(ReflectionValid, 0f);
			binding.Face.SetPropertyBlock(properties);
		}
		binding = next;
		if (next.Face) {
			properties ??= new MaterialPropertyBlock();
			next.Face.GetPropertyBlock(properties);
			properties.SetTexture(ReflectionTexture, next.Texture);
			properties.SetMatrix(ReflectionMatrix, next.ViewProjection);
			properties.SetFloat(ReflectionValid, 1f);
			next.Face.SetPropertyBlock(properties);
		}
	}

	private void RemoveExpiredCameras() {
		foreach (Camera camera in cameraPasses.Keys) {
			if (!camera)
				expiredCameras.Add(camera);
		}
		foreach (Camera camera in expiredCameras) {
			ReleasePasses(cameraPasses[camera]);
			cameraPasses.Remove(camera);
		}
		expiredCameras.Clear();
	}

	private void ReleasePasses(ReflectionPass[] passes) {
		foreach (ReflectionPass pass in passes) {
			if (pass == null)
				continue;
			ReleaseTexture(pass);
			if (pass.Camera)
				Dispose(pass.Camera.gameObject);
		}
	}

	private void ReleaseTexture(ReflectionPass pass) {
		if (pass.Texture) {
			if (binding.Texture == pass.Texture)
				ApplyBinding(default);
			if (pass.Camera)
				pass.Camera.targetTexture = null;
			pass.Texture.Release();
			Dispose(pass.Texture);
			pass.Texture = null;
		}
	}

	private static void Dispose(Object resource) {
		if (Application.isPlaying)
			Destroy(resource);
		else
			DestroyImmediate(resource);
	}
}
