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

	private void Update() {

		_currentAngle += _speed * Time.deltaTime;

		transform.rotation = Quaternion.identity;
		transform.position = _target.position;
		transform.position += Vector3.up * _height;
		transform.position += Quaternion.Euler(0f, _currentAngle, 0f) * Vector3.forward * _distance;

	}

	public void SetCamera(bool active) {
		GetComponentInChildren<CinemachineCamera>().enabled = active;
	}

}