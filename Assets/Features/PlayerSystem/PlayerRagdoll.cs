using System.Linq;
using UnityEngine;

public class PlayerRagdoll : MonoBehaviour {

	[SerializeField]
	private Rigidbody[] _exceptedRigidbodies;

	[SerializeField]
	private Collider[] _exceptedColliders;

	private Rigidbody[] _rigidbodies;
	private Collider[] _colliders;

	public Player Owner { get; set; }

	private void Start() {
		_rigidbodies = GetComponentsInChildren<Rigidbody>()
			.Except(_exceptedRigidbodies)
			.ToArray();
		_colliders = GetComponentsInChildren<Collider>()
			.Except(_exceptedColliders)
			.ToArray();
		SetRagdoll(false);
	}

	public void SetRagdoll(bool enabled) {

		Owner.AnimatorController.TargetAnimator.enabled = !enabled;	
		
		foreach (var rigidbody in _rigidbodies) {
			rigidbody.isKinematic = !enabled;
		}

		foreach (var collider in _colliders) {
			collider.enabled = enabled;
		}

	}

}