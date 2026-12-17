using Unity.Cinemachine;
using UnityEngine;

public class PlayerTPCameraHolder : MonoBehaviour {

	[SerializeField]
	private float _speed;

	[SerializeField]
	private float _height;

	[SerializeField]
	private float _distance;

	[SerializeField, Min(0f)]
	private float _collisionRadius = 0.2f;

	[SerializeField, Min(0f)]
	private float _collisionOffset = 0.05f;

	[SerializeField, Min(0f)]
	private float _returnSpeed = 10f;

	[SerializeField]
	private Transform _target;

	private float _currentAngle;
	private float _currentDistance;
	private int _collisionMask;

	private void Awake() {
		_collisionMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
		_currentDistance = _distance;
	}

	private void LateUpdate() {

		_currentAngle = Mathf.Repeat(
			_currentAngle + _speed * Time.deltaTime, 360f
		);

		var rotation = Quaternion.Euler(0f, _currentAngle, 0f);
		var pivot = _target.position + Vector3.up * _height;
		var direction = rotation * Vector3.back;

		var targetDistance = _distance;

		if (Physics.SphereCast(
			pivot,
			_collisionRadius,
			direction,
			out var hit,
			_distance,
			_collisionMask,
			QueryTriggerInteraction.Ignore
		)) {
			targetDistance = Mathf.Max(0f, hit.distance - _collisionOffset);
		}

		if (targetDistance < _currentDistance) {
			_currentDistance = targetDistance;
		} else {
			_currentDistance = Mathf.MoveTowards(
				_currentDistance,
				targetDistance,
				_returnSpeed * Time.deltaTime
			);
		}

		var position = pivot + direction * _currentDistance;

		transform.SetPositionAndRotation(position, rotation);

	}

	public void SetCamera(bool active) {
		GetComponentInChildren<CinemachineCamera>().enabled = active;
	}

}