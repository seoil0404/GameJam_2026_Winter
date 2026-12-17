using Unity.Cinemachine;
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

	[SerializeField]
	private float _fovMultiplicationSpeed = 1f;

	private float _initialFov;
	private float _pitch;
	private Vector3 _positionOffset;
	private CinemachineCamera _camera;

	//======================================================================| Properties
	
	public float CameraSpeed => _cameraSpeed;
	public float Sprinting { get; set; }
	public Player Owner { get; set; }

	//======================================================================| Unity Methods

	private void Awake() {
		_camera = GetComponentInChildren<CinemachineCamera>();
	}

	private void Start() {

		_positionOffset = Quaternion.Inverse(transform.parent.rotation)
			* (transform.position - _headBone.position);

		_pitch = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);

		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;

		_initialFov =_camera.Lens.FieldOfView;

	}

	private void Update() {

		if (Owner.IsDead || Owner.IsSused) return; 

		_pitch -= Input.GetAxisRaw("Mouse Y") * _cameraSpeed;

		_pitch = Mathf.Clamp(
			_pitch,
			_cameraUpperLimit,
			_cameraLowerLimit
		);

		transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

	}

	private void LateUpdate() {
		UpdateFov();
		transform.position = _headBone.position
			+ transform.parent.rotation * _positionOffset;
	}

	private void OnDisable() {
		_camera.Lens.FieldOfView = _initialFov;
	}

	//======================================================================| Methods

	private void UpdateFov() {

		var target = Mathf.Lerp(
			_initialFov,
			_initialFov * _fovMultiplicationOnRun,
			Sprinting
		);

		var factor = 1f - Mathf.Exp(-_fovMultiplicationSpeed * Time.deltaTime);
		_camera.Lens.FieldOfView = Mathf.Lerp(_camera.Lens.FieldOfView, target, factor);

	}

	public void SetCamera(bool active) {
		GetComponentInChildren<CinemachineCamera>().enabled = active;
	}

}