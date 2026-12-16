using Unity.Cinemachine;
using UnityEngine;

public class PlayerTPCameraHolder : MonoBehaviour {

	[SerializeField]
	private float _speed;

	[SerializeField]
	private float _height;

	[SerializeField]
	private float _distance;

	private float _currentAngle;

	[SerializeField]
	private Transform _target;

	private void LateUpdate() {

		_currentAngle = Mathf.Repeat(
			_currentAngle + _speed * Time.deltaTime, 360f
		);

		var rotation = Quaternion.Euler(0f, _currentAngle, 0f);
		var pivot = _target.position + Vector3.up * _height;
		var position = pivot - rotation * Vector3.forward * _distance;

		transform.SetPositionAndRotation(position, rotation);

	}

	public void SetCamera(bool active) {
		GetComponentInChildren<CinemachineCamera>().enabled = active;
	}

}