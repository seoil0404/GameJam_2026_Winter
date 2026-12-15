using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(EntityAnimatorController))]
public class Player : MonoBehaviour {

	//======================================================================| Fields

	public const float Height = 1.7f;

	[SerializeField, Min(0f)]
	private float _crouchingSpeed;

	[SerializeField, Min(0f)]
	private float _walkingSpeed;

	[SerializeField, Min(0f)]
	private float _sprintingSpeed;

	[SerializeField, Min(0f)]
	private float _jumpForce;

	private Rigidbody _rigidbody;
	private CapsuleCollider _collider;
	private PlayerCameraHolder _cameraHolder;
	private EntityAnimatorController _animatorController;

	private Vector2 _inputDirection;
	private Vector3 _previousPosition;
	
	private float _yaw;

	//======================================================================| Properties

	public bool IsSprinting { get; private set; }

	public bool IsCrouching {
		get => _animatorController.IsCrouching;
		private set => _animatorController.IsCrouching = value;
	}

	public Vector3 PhysicalVelocity { get; private set; }

	public bool IsOnGround {

		get {

			var bounds = _collider.bounds;
			var radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.9f;

			var origin = bounds.center;
			origin.y = bounds.min.y + radius + 0.05f;

			return Physics.SphereCast(origin, radius, Vector3.down, out _, 0.075f);

		}

	}

	//======================================================================| Unity Methods

	private void Awake() {

		InGameManager.Instance.Player = this;

		_collider = GetComponent<CapsuleCollider>();
		_rigidbody = GetComponent<Rigidbody>();
		_cameraHolder = GetComponentInChildren<PlayerCameraHolder>();
		_animatorController = GetComponent<EntityAnimatorController>();

	}

	private void Start() {
	
		_animatorController.InitializeSpeeds(
			_crouchingSpeed,
			_walkingSpeed,
			_sprintingSpeed
		);
		
		_yaw = _rigidbody.rotation.eulerAngles.y;
		_previousPosition = _rigidbody.position;

	}

	private void Update() {
		HorizontalCameraMovement();
		UpdateInput();
	}

	private void FixedUpdate() {
		UpdatePhysicalVelocity();
		UpdateMovement();
		UpdateFlying();
	}

	//======================================================================| Methods

	private void UpdateInput() {

		if (Input.GetKeyDown(KeyCode.C))
			IsCrouching = !IsCrouching;

		if (Input.GetKeyDown(KeyCode.Space)) {
			if (IsCrouching) IsCrouching = false;
			else if (IsOnGround) Jump();
		}

		IsSprinting = Input.GetKey(KeyCode.LeftShift) && !IsCrouching;

		_inputDirection = Vector2.zero;

		if (Input.GetKey(KeyCode.W)) _inputDirection += Vector2.up;
		if (Input.GetKey(KeyCode.S)) _inputDirection += Vector2.down;
		if (Input.GetKey(KeyCode.D)) _inputDirection += Vector2.right;
		if (Input.GetKey(KeyCode.A)) _inputDirection += Vector2.left;

		_inputDirection.Normalize();

	}

	private void UpdatePhysicalVelocity() {

		var position = _rigidbody.position;

		PhysicalVelocity = 
			(position - _previousPosition) / Time.fixedDeltaTime;

		_previousPosition = position;

		var localVelocity = transform.InverseTransformDirection(
			PhysicalVelocity
		);

		_animatorController.HorizontalVelocity = new Vector2(
			localVelocity.x,
			localVelocity.z
		);

	}

	private void UpdateMovement() {

		var speed = IsCrouching
			? _crouchingSpeed
			: IsSprinting
				? _sprintingSpeed
				: _walkingSpeed;

		var rotation = Quaternion.Euler(0f, _yaw, 0f);
		var direction = rotation * new Vector3(
			_inputDirection.x,
			0f,
			_inputDirection.y
		);

		_rigidbody.MoveRotation(rotation);

		_rigidbody.linearVelocity = new Vector3(
			direction.x * speed,
			_rigidbody.linearVelocity.y,
			direction.z * speed
		);

	}

	private void Jump() {
		_animatorController.Jump();
		_rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
	}

	private void UpdateFlying() {
		_animatorController.IsOnGround = IsOnGround;
	}

	private void HorizontalCameraMovement() {
		_yaw += Input.GetAxisRaw("Mouse X") * _cameraHolder.CameraSpeed;
		_yaw = Mathf.Repeat(_yaw, 360f);
	}

}