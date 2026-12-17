using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

internal static class KyeomsHDRPValidation {

	private const string ParticleGraphGuid = "48356d57c9cf49645a6f11246edc0508";
	private const string TestGraphGuid = "d51dce81ad963124a8166058597d6366";

	[MenuItem("Tools/Kyeoms FX/Validate HDRP Materials")]
	private static void ValidateMaterials() {

		var graphPath = AssetDatabase.GUIDToAssetPath(ParticleGraphGuid);
		if (string.IsNullOrEmpty(graphPath)) {
			Debug.LogError("Kyeoms FX shader graph not found.");
			return;
		}

		var root = Path.GetDirectoryName(Path.GetDirectoryName(graphPath)).Replace('\\', '/');
		var count = 0;
		foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { root + "/Materials" })) {
			var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
			if (material == null || material.shader == null) continue;
			var shaderGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(material.shader));
			if (shaderGuid != ParticleGraphGuid && shaderGuid != TestGraphGuid) continue;

			if (shaderGuid == ParticleGraphGuid) {
				SetFloat(material, "_SurfaceType", 1f);
				SetFloat(material, "_BlendMode", material.name.EndsWith("_add") ? 1f : 0f);
				SetFloat(material, "_RenderQueueType", 4f);
				SetFloat(material, "_DoubleSidedEnable", 1f);
				SetFloat(material, "_TransparentZWrite", 0f);
				SetFloat(material, "_ZWrite", 0f);
				SetFloat(material, "_EnableFogOnTransparent", 0f);
				material.renderQueue = 3000;
			}
			HDMaterial.ValidateMaterial(material);
			if (shaderGuid == ParticleGraphGuid) material.SetShaderPassEnabled("ShadowCaster", false);
			EditorUtility.SetDirty(material);
			count++;
			if (ShaderUtil.ShaderHasError(material.shader)) Debug.LogError("Shader compile error: " + material.shader.name, material);
		}
		AssetDatabase.SaveAssets();
		Debug.Log($"Kyeoms FX: validated {count} HDRP materials.");

	}

	private static void SetFloat(Material material, string property, float value) {
		if (material.HasProperty(property)) material.SetFloat(property, value);
	}

}
