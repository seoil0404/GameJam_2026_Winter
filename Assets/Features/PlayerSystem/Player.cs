using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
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
	private EntityAnimatorController _animatorController;

	private Vector2 _inputDirection;
	private Vector3 _previousPosition;

	//======================================================================| Properties

	public bool IsSprinting { get; private set; }

	public bool IsCrouching {
		get => _animatorController.IsCrouching;
		private set => _animatorController.IsCrouching = value;
	}

	public Vector3 PhysicalVelocity { get; private set; }

	//======================================================================| Unity Methods

	private void Awake() {

		InGameManager.Instance.Player = this;

		_rigidbody = GetComponent<Rigidbody>();
		_animatorController = GetComponent<EntityAnimatorController>();

		_animatorController.InitializeSpeeds(
			_crouchingSpeed,
			_walkingSpeed,
			_sprintingSpeed
		);

	}

	private void Start() {
		_previousPosition = _rigidbody.position;
	}

	private void Update() {
		UpdateInput();
	}

	private void FixedUpdate() {
		UpdatePhysicalVelocity();
		UpdateMovement();
	}

	//======================================================================| Methods

	private void UpdateInput() {

		if (Input.GetKeyDown(KeyCode.C))
			IsCrouching = !IsCrouching;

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

		_rigidbody.linearVelocity = new Vector3(
			_inputDirection.x * speed,
			_rigidbody.linearVelocity.y,
			_inputDirection.y * speed
		);

	}

}