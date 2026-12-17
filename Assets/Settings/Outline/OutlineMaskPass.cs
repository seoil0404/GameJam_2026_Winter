using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Features.Interactable;

[Serializable]
public class OutlineMaskPass : CustomPass {

	[SerializeField]
	private Material _maskMaterial;

	[SerializeField]
	private int _shaderPassIndex;

	protected override void Execute(CustomPassContext ctx) {

		int shaderPassIndex = _maskMaterial.FindPass("ForwardOnly");
		if (shaderPassIndex < 0) return;

		if (_maskMaterial == null) return;


		foreach (var target in InteractableObject.Instances) {

			if (!target.IsOutlined) continue;

			foreach (var renderer in target.Renderers) {

				if (renderer == null) continue;
				if (!renderer.enabled) continue;
				if (!renderer.gameObject.activeInHierarchy) continue;

				Mesh mesh = null;

				if (renderer is SkinnedMeshRenderer skinned) {
					mesh = skinned.sharedMesh;
				} else if (renderer.TryGetComponent<MeshFilter>(out var filter)) {
					mesh = filter.sharedMesh;
				}

				if (mesh == null) continue;

				for (int i = 0; i < mesh.subMeshCount; i++) {
					ctx.cmd.DrawRenderer(
						renderer,
						_maskMaterial,
						i,
						_shaderPassIndex
					);
				}

			}

		}

	}

}