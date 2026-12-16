using System.Linq;
using UnityEngine;

public class PlayerRagdoll : MonoBehaviour {

	[SerializeField]
	private Rigidbody[] _exceptedRigidbodies;

	[SerializeField]
	private Collider[] _exceptedColliders;

	private Rigidbody[] _rigidbodies;
	private Collider[] _colliders;

	private MonoBehaviour[] _excepted;
	private MonoBehaviour[] _ragdollComponents;

	private void Start() {
		_rigidbodies = GetComponentsInChildren<Rigidbody>()
			.Except(_exceptedRigidbodies)
			.ToArray();
		_colliders = GetComponentsInChildren<Collider>()
			.Except(_exceptedColliders)
			.ToArray();
		_excepted = _exceptedRigidbodies
			.Cast<MonoBehaviour>()
			.Concat(_exceptedColliders.Cast<MonoBehaviour>())
			.ToArray();
		_ragdollComponents = _rigidbodies
			.Cast<MonoBehaviour>()
			.Concat(_colliders.Cast<MonoBehaviour>())
			.ToArray();
	}

	public void SetRagdoll(bool enabled) {

		foreach (var component in _excepted)
			component.enabled = !enabled;

		foreach (var component in _ragdollComponents)
			component.enabled = enabled;

	}

}