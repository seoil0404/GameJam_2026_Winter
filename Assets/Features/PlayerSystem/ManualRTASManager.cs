using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[RequireComponent(typeof(Camera))]
public class ManualRTASManager : MonoBehaviour {

	[SerializeField]
	private Renderer[] _renderers;

	private Camera _camera;
	private RayTracingAccelerationStructure _rtas;

	private void OnEnable() {
		_camera = GetComponent<Camera>();
		_rtas = new RayTracingAccelerationStructure();
	}

	private void LateUpdate() {

		if (RenderPipelineManager.currentPipeline is not HDRenderPipeline)
			return;

		var hdCamera = HDCamera.GetOrCreate(_camera);
		var effects = HDRenderPipeline.EvaluateEffectsParameters(
			hdCamera, true, false
		);

		_rtas.ClearInstances();

		foreach (var renderer in _renderers) {

			if (renderer == null || !renderer.enabled)
				continue;

			HDRenderPipeline.AddInstanceToRAS(
				_rtas,
				renderer,
				effects,
				ref hdCamera.transformsDirty,
				ref hdCamera.materialsDirty
			);

		}

		_rtas.Build(_camera.transform.position);
		hdCamera.rayTracingAccelerationStructure = _rtas;

	}

	private void OnDisable() {

		HDCamera.GetOrCreate(_camera)
			.rayTracingAccelerationStructure = null;

		_rtas?.Dispose();
		_rtas = null;

	}

}