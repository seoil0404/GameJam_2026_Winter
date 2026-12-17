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

		private readonly Dictionary<Mesh, Mesh> _outlineMeshes = new();

		public bool IsRotating { get; private set; }

		private void Awake() {
			BakeOutlineNormals();
		}

		private void BakeOutlineNormals() {

			foreach (var filter in GetComponentsInChildren<MeshFilter>(true)) {

				var source = filter.sharedMesh;

				if (source == null || !source.isReadable) continue;

				if (!_outlineMeshes.TryGetValue(source, out var mesh)) {

					mesh = Instantiate(source);

					var vertices = mesh.vertices;
					var normals = mesh.normals;

					var normalSums = new Dictionary<Vector3, Vector3>();
					var smoothNormals = new List<Vector3>(vertices.Length);

					for (int i = 0; i < vertices.Length; i++) {
						normalSums.TryGetValue(vertices[i], out var sum);
						normalSums[vertices[i]] = sum + normals[i];
					}

					for (int i = 0; i < vertices.Length; i++) {
						smoothNormals.Add(normalSums[vertices[i]].normalized);
					}

					mesh.SetUVs(2, smoothNormals);

					_outlineMeshes.Add(source, mesh);

				}

				filter.sharedMesh = mesh;

			}

		}

		public void Rotate() {
			if (IsRotating) return;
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

		private void OnDisable() {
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