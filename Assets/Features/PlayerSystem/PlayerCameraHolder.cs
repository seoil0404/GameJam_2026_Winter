using UnityEngine;

public class PlayerCameraHolder : MonoBehaviour {

	[SerializeField]
	private Transform _headBone;

	[SerializeField]
	private float _cameraUpperLimit = -80f;

	[SerializeField]
	private float _cameraLowerLimit = 80f;

	[SerializeField, Min(0f)]
	private float _cameraSpeed = 1f;

	[SerializeField]
	private float _fovMultiplicationOnRun = 1f;

	private float _initialFov;
	private float _pitch;
	private Vector3 _positionOffset;

	//======================================================================| Properties
	
	public float CameraSpeed => _cameraSpeed;
	public bool IsRunning { get; set; }

	//======================================================================| Unity Methods

	private void Start() {

		_positionOffset = Quaternion.Inverse(transform.parent.rotation)
			* (transform.position - _headBone.position);

		_pitch = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);

		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;

	}

	private void Update() {

		_pitch -= Input.GetAxisRaw("Mouse Y") * _cameraSpeed;

		_pitch = Mathf.Clamp(
			_pitch,
			_cameraUpperLimit,
			_cameraLowerLimit
		);

		transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

	}

	private void LateUpdate() {
		transform.position = _headBone.position
			+ transform.parent.rotation * _positionOffset;
	}

}