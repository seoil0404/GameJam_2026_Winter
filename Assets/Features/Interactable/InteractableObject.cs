using System;
using System.Collections;
using Extension;
using UnityEngine;
using UnityEngine.Events;

namespace Features.Interactable {
	public class InteractableObject: MonoBehaviour {
		[SerializeField, Min(0f)] private float rotationDuration = 1f;
		[SerializeField] private float rotationAngle = 90f;
		[SerializeField] private Vector3 rotationAxis = Vector3.up;
		[field: SerializeField] public KeyCode KeyCode = KeyCode.Mouse0;
		[field: SerializeField] public UnityEvent Command;
		
		public bool IsRotating { get; private set; }

		public void Rotate() {
			if (IsRotating) return;
			StartCoroutine(RotateRoutine());
		}

		private IEnumerator RotateRoutine()
		{
			IsRotating = true;

			Quaternion startRotation = transform.localRotation;
			Quaternion targetRotation = startRotation * Quaternion.AngleAxis(rotationAngle, rotationAxis);

			float elapsed = 0f;
			while (elapsed < rotationDuration)
			{
				elapsed += Time.deltaTime;
				float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / rotationDuration));
				transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
				yield return null;
			}

			transform.localRotation = targetRotation;
			IsRotating = false;
		}

		private void OnDisable()
		{
			IsRotating = false;
		}
	}
}