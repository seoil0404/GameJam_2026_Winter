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
	private EntityAnimatorController _animatorController;

	private float _colliderRadius;
	private Vector2 _inputDirection;
	private Vector3 _previousPosition;

	//======================================================================| Properties

	public bool IsSprinting { get; private set; }

	public bool IsCrouching {
		get => _animatorController.IsCrouching;
		private set => _animatorController.IsCrouching = value;
	}

	public Vector3 PhysicalVelocity { get; private set; }

	public bool IsOnGround {

		get {

			var startPosition = transform.position + Vector3.up * _colliderRadius;	
			Ray ray = new(startPosition, Vector3.down);

			return Physics.SphereCast(ray, _colliderRadius, out var hit, 0.01f);

		}

	}

	//======================================================================| Unity Methods

	private void Awake() {

		InGameManager.Instance.Player = this;

		_collider = GetComponent<CapsuleCollider>();
		_rigidbody = GetComponent<Rigidbody>();
		_animatorController = GetComponent<EntityAnimatorController>();

	}

	private void Start() {

		_animatorController.InitializeSpeeds(
			_crouchingSpeed,
			_walkingSpeed,
			_sprintingSpeed
		);
		
		_colliderRadius = _collider.radius;
		_previousPosition = _rigidbody.position;

	}

	private void Update() {
		print(IsOnGround);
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

		if (Input.GetKeyDown(KeyCode.Space)) {
			if (IsCrouching) IsCrouching = false;
			if (IsOnGround) Jump();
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

		_rigidbody.linearVelocity = new Vector3(
			_inputDirection.x * speed,
			_rigidbody.linearVelocity.y,
			_inputDirection.y * speed
		);
		
	}

	private void Jump() {
		_animatorController.Jump();
		_rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
	}

}