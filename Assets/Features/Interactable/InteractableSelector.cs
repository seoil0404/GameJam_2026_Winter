using System;
using Features.UI;
using UnityEngine;

namespace Features.Interactable {
	public class InteractableSelector: MonoBehaviour {
		[SerializeField] private float _interactableRange = 10;
		[SerializeField] private SerifData _interactTutorial;
		private InteractableObject _object;

		private void Awake() {
			PlayerPrefs.SetInt("InteractTutorial", 0);
		}
		
		private void Update() {
			if (InGameManager.Instance.Player.IsDead) {
				UIManager.Instance.Interaction.Show(false);
				return;
			}
			
			SelectUpdate();
			UIManager.Instance.Interaction.Show(_object != null);

			if (_object == null) return;
			if (Input.GetKeyDown(_object.KeyCode)) {
				_object.Command?.Invoke();
			}
		}

		private void SelectUpdate() {
			var dir = transform.rotation * Vector3.forward;
			if (!Physics.Raycast(transform.position, dir, out var hit, _interactableRange, ~LayerMask.NameToLayer("Player"))) {
				if (_object != null) {
					if (_object.IsOutlined) {
						UI.UIManager.Instance.Aim.Expand();
						_object.IsOutlined = false;
					}
				}
				_object = null;
				return;
			}

			_object = Find(hit.transform);
			if (_object != null) {
				UIManager.Instance.Aim.Shrink();
				_object.IsOutlined = true;
			}
				
			
			if (_object != null && PlayerPrefs.GetInt("InteractTutorial") ==  0) {
				PlayerPrefs.SetInt("InteractTutorial", 1);
				UIManager.Instance.Serif.Request(_interactTutorial);
			}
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