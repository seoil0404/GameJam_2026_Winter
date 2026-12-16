using System;
using Features.UI;
using UnityEngine;

namespace Features.Interactable {
	public class InteractableSelector: MonoBehaviour {
		[SerializeField] private float _interactableRange = 10;
		private InteractableObject _object;
		private void Update() {
			if (InGameManager.Instance.Player.IsDead) {
				UIManager.Instance.Interaction.Show(false);
				return;
			}
			
			SelectUpdate();
			UIManager.Instance.Interaction.Show(_object != null);

			if (_object == null) return;
			Debug.Log(_object.KeyCode);
			if (Input.GetKeyDown(_object.KeyCode)) {
				Debug.Log("D");
				_object.Command?.Invoke();
			}
		}

		private void SelectUpdate() {
			var dir = transform.rotation * Vector3.forward;
			if (!Physics.Raycast(transform.position, dir, out var hit, _interactableRange, ~LayerMask.NameToLayer("Player"))) {
				_object = null;
				return;
			}

			_object = Find(hit.transform);
		}

		private InteractableObject Find(Transform pObject) {
			if (pObject.TryGetComponent(typeof(InteractableObject), out var component)) {
				return component as InteractableObject;
			}
			
			if (pObject.parent == null) {
				return null;
			}
			return Find(pObject.parent);
		}

		private void OnDrawGizmos() {
			Gizmos.color = Color.red;
			Gizmos.DrawRay(transform.position, transform.rotation * Vector3.forward * _interactableRange);
		}
	}
}