using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Features.Interactable {

	public class InteractableObject : MonoBehaviour {

		[SerializeField, Min(0f)] private float rotationDuration = 1f;
		[SerializeField] private float rotationAngle = 90f;
		[SerializeField] private Vector3 rotationAxis = Vector3.up;

		[field: SerializeField] public KeyCode KeyCode = KeyCode.Mouse0;
		[field: SerializeField] public UnityEvent Command;
		
		public static IReadOnlyCollection<InteractableObject> Instances => _instances;

		private static readonly HashSet<InteractableObject> _instances = new();

		[field: SerializeField]
		public bool IsOutlined { get; set; }

		public Renderer[] Renderers { get; private set; }

		private readonly Dictionary<Mesh, Mesh> _outlineMeshes = new();

		public bool IsRotating { get; private set; }

		public void Rotate() {
			if (IsRotating) return;
			AudioManager.PlaySfxAt(SoundId.MirrorMove, transform.position);
			StartCoroutine(RotateRoutine());
		}

		private IEnumerator RotateRoutine() {

			IsRotating = true;

			var startRotation = transform.localRotation;
			var targetRotation = startRotation
				* Quaternion.AngleAxis(rotationAngle, rotationAxis);

			float elapsed = 0f;

			while (elapsed < rotationDuration) {

				elapsed += Time.deltaTime;

				float t = Mathf.SmoothStep(
					0f, 1f,
					Mathf.Clamp01(elapsed / rotationDuration)
				);

				transform.localRotation = Quaternion.Slerp(
					startRotation, targetRotation, t
				);

				yield return null;

			}

			transform.localRotation = targetRotation;
			IsRotating = false;

		}

		private void OnEnable() {
			Renderers = GetComponentsInChildren<Renderer>(true);
			_instances.Add(this);
		}

		private void OnDisable() {
			_instances.Remove(this);
			StopAllCoroutines();
			IsRotating = false;
		}

		private void OnDestroy() {

			foreach (var mesh in _outlineMeshes.Values) {
				Destroy(mesh);
			}

			_outlineMeshes.Clear();

		}

	}

}