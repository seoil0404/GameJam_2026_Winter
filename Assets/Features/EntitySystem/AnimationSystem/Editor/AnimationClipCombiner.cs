using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class AnimationClipCombiner : EditorWindow {

	[SerializeField] private AnimationClip _upperBody;
	[SerializeField] private AnimationClip _lowerBody;
	[SerializeField] private bool _spine = true;
	[SerializeField] private bool _head = true;
	[SerializeField] private bool _arms = true;
	[SerializeField] private bool _fingers = true;
	[SerializeField] private bool _neutralizeMissing = true;
	[SerializeField] private bool _removeHandIK = true;

	[MenuItem("Tools/Animation/Clip Combiner")]
	private static void Open() {
		GetWindow<AnimationClipCombiner>("Clip Combiner");
	}

	private void OnGUI() {

		EditorGUILayout.LabelField("Humanoid Animation Clip Combiner", EditorStyles.boldLabel);
		EditorGUILayout.HelpBox("Copies upper-body muscle curves into a duplicate of the lower-body clip. Duration, leg curves, root motion and clip settings come from the lower-body clip.", MessageType.Info);

		_upperBody = (AnimationClip)EditorGUILayout.ObjectField("Upper Body", _upperBody, typeof(AnimationClip), false);
		_lowerBody = (AnimationClip)EditorGUILayout.ObjectField("Lower Body (Base)", _lowerBody, typeof(AnimationClip), false);

		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Replace Upper Body", EditorStyles.boldLabel);
		_spine = EditorGUILayout.ToggleLeft("Spine / Chest", _spine);
		_head = EditorGUILayout.ToggleLeft("Neck / Head / Face", _head);
		_arms = EditorGUILayout.ToggleLeft("Shoulders / Arms / Hands", _arms);
		_fingers = EditorGUILayout.ToggleLeft("Fingers", _fingers);
		_neutralizeMissing = EditorGUILayout.ToggleLeft("Reset missing muscles to zero", _neutralizeMissing);
		using (new EditorGUI.DisabledScope(!_arms)) {
			_removeHandIK = EditorGUILayout.ToggleLeft("Remove base hand IK goal curves", _removeHandIK);
		}

		string error = GetValidationError();
		if (error != null) {
			EditorGUILayout.HelpBox(error, MessageType.Warning);
		} else {
			EditorGUILayout.LabelField("Output Length", $"{_lowerBody.length:F3} s");
			EditorGUILayout.LabelField("Upper Body Time Scale", $"{_lowerBody.length / _upperBody.length:F3}x");
			EditorGUILayout.HelpBox("Upper-body keys are remapped by normalized time. Footstep phase is not automatically synchronized. Removing hand IK may require disabling IK Pass or adjusting custom IK.", MessageType.None);
		}

		using (new EditorGUI.DisabledScope(error != null)) {
			if (GUILayout.Button("Combine and Save", GUILayout.Height(32))) {
				SaveCombinedClip();
			}
		}

	}

	private string GetValidationError() {

		if (_upperBody == null || _lowerBody == null) {
			return "Assign both animation clips.";
		}
		if (!_upperBody.humanMotion || !_lowerBody.humanMotion) {
			return "Both clips must use Humanoid rigs (FBX > Rig > Animation Type).";
		}
		if (_upperBody.length <= 0f || _lowerBody.length <= 0f) {
			return "Both clips must have a positive duration.";
		}
		if (!_spine && !_head && !_arms && !_fingers) {
			return "Select at least one upper-body region.";
		}
		return null;

	}

	private void SaveCombinedClip() {

		string path = EditorUtility.SaveFilePanelInProject("Save Combined Animation", _lowerBody.name + "_Combined", "anim", "Choose an output asset path.");
		if (string.IsNullOrEmpty(path)) {
			return;
		}
		path = AssetDatabase.GenerateUniqueAssetPath(path);
		AnimationClip result = null;

		try {
			float duration = _lowerBody.length;
			float timeScale = duration / _upperBody.length;
			var sourceCurves = new Dictionary<string, AnimationCurve>(StringComparer.Ordinal);
			var sourceBindings = new Dictionary<string, EditorCurveBinding>(StringComparer.Ordinal);

			foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(_upperBody)) {
				if (!IsSelectedMuscle(binding)) {
					continue;
				}
				AnimationCurve curve = AnimationUtility.GetEditorCurve(_upperBody, binding);
				if (curve == null || curve.length == 0) {
					continue;
				}
				string name = GetMuscleKey(binding.propertyName);
				sourceCurves[name] = ScaleTime(curve, timeScale);
				sourceBindings[name] = binding;
			}

			if (sourceCurves.Count == 0) {
				throw new InvalidOperationException("No selected upper-body muscle curves were found. Check the source clip and Humanoid import mask.");
			}

			result = Instantiate(_lowerBody);
			result.name = System.IO.Path.GetFileNameWithoutExtension(path);
			var bindings = new List<EditorCurveBinding>();
			var curves = new List<AnimationCurve>();
			var used = new HashSet<string>(StringComparer.Ordinal);
			int copied = 0;
			int reset = 0;
			int removedIK = 0;

			foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(_lowerBody)) {
				if (_arms && _removeHandIK && IsHandIK(binding)) {
					bindings.Add(binding);
					curves.Add(null);
					removedIK++;
					continue;
				}
				if (!IsSelectedMuscle(binding)) {
					continue;
				}
				string name = GetMuscleKey(binding.propertyName);
				if (sourceCurves.TryGetValue(name, out AnimationCurve curve)) {
					bindings.Add(binding);
					curves.Add(curve);
					used.Add(name);
					copied++;
				} else if (_neutralizeMissing) {
					bindings.Add(binding);
					curves.Add(AnimationCurve.Constant(0f, duration, 0f));
					reset++;
				}
			}

			foreach (var pair in sourceCurves) {
				if (used.Contains(pair.Key)) {
					continue;
				}
				bindings.Add(sourceBindings[pair.Key]);
				curves.Add(pair.Value);
				copied++;
			}

			AnimationUtility.SetEditorCurves(result, bindings.ToArray(), curves.ToArray());
			AnimationUtility.SetAnimationClipSettings(result, AnimationUtility.GetAnimationClipSettings(_lowerBody));

			if (!result.humanMotion) {
				throw new InvalidOperationException("The generated clip lost its Humanoid motion data.");
			}
			if (Mathf.Abs(result.length - duration) > 0.001f) {
				Debug.LogWarning($"Combined clip duration changed from {duration:F3}s to {result.length:F3}s. Check clip bounds.");
			}

			AssetDatabase.CreateAsset(result, path);
			AssetDatabase.SaveAssets();
			Selection.activeObject = result;
			EditorGUIUtility.PingObject(result);
			Debug.Log($"Combined clip saved: {path}\nCopied: {copied}, reset: {reset}, removed hand IK curves: {removedIK}", result);
			ShowNotification(new GUIContent($"Saved {copied} muscle curves"));
		} catch (Exception exception) {
			if (result != null && !AssetDatabase.Contains(result)) {
				DestroyImmediate(result);
			}
			Debug.LogException(exception);
			EditorUtility.DisplayDialog("Clip Combiner", exception.Message, "OK");
		}

	}

	private static AnimationCurve ScaleTime(AnimationCurve source, float scale) {

		Keyframe[] keys = source.keys;
		for (int i = 0; i < keys.Length; i++) {
			Keyframe key = keys[i];
			key.time *= scale;
			// Tangents are derivatives with respect to time.
			key.inTangent /= scale;
			key.outTangent /= scale;
			keys[i] = key;
		}

		return new AnimationCurve(keys) {
			preWrapMode = source.preWrapMode,
			postWrapMode = source.postWrapMode
		};

	}

	private bool IsSelectedMuscle(EditorCurveBinding binding) {

		if (binding.type != typeof(Animator) || !string.IsNullOrEmpty(binding.path)) {
			return false;
		}

		string name = GetMuscleKey(binding.propertyName);
		if (StartsWithAny(name, "leftthumb", "leftindex", "leftmiddle", "leftring", "leftlittle", "rightthumb", "rightindex", "rightmiddle", "rightring", "rightlittle")) {
			return _fingers;
		}
		if (StartsWithAny(name, "leftshoulder", "leftarm", "leftforearm", "lefthand", "rightshoulder", "rightarm", "rightforearm", "righthand")) {
			return _arms && !IsHandIK(binding);
		}
		if (StartsWithAny(name, "spine", "chest", "upperchest")) {
			return _spine;
		}
		if (StartsWithAny(name, "neck", "head", "lefteye", "righteye", "jaw")) {
			return _head;
		}
		return false;

	}

	private static bool IsHandIK(EditorCurveBinding binding) {

		if (binding.type != typeof(Animator) || !string.IsNullOrEmpty(binding.path)) {
			return false;
		}
		return StartsWithAny(binding.propertyName, "LeftHandT.", "LeftHandQ.", "RightHandT.", "RightHandQ.");

	}

	private static string GetMuscleKey(string name) {

		// Humanoid finger bindings can use LeftHand.Thumb.* rather than Left Thumb *.
		string key = name.Replace(" ", "").Replace(".", "").Replace("-", "").ToLowerInvariant();
		foreach (string side in new[] { "left", "right" }) {
			string hand = side + "hand";
			if (StartsWithAny(key, hand + "thumb", hand + "index", hand + "middle", hand + "ring", hand + "little")) {
				return side + key.Substring(hand.Length);
			}
		}
		return key;

	}

	private static bool StartsWithAny(string value, params string[] prefixes) {

		foreach (string prefix in prefixes) {
			if (value.StartsWith(prefix, StringComparison.Ordinal)) {
				return true;
			}
		}
		return false;

	}

}
