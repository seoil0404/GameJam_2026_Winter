using Extension;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(EntityAnimatorController))]
public class Player : MonoBehaviour {

	//======================================================================| Fields

	public const float Height = 1.7f;

	[SerializeField]
	private float _crouchingSpeed;

	[SerializeField]
	private float _walkingSpeed;

	[SerializeField]
	private float _sprintingSpeed;

	[SerializeField]
	private float _jumpForce;

	private Rigidbody _rigidbody;
	private EntityAnimatorController _animatorController;
	private PlayerCameraHolder _cameraHolder;

	private Vector3 _previousPosition;

	//======================================================================| Properties

	public bool IsSprinting { get; private set; } = false;

	public bool IsCrouching {
		get => _animatorController.IsCrouching;
		private set {
			_animatorController.IsCrouching = value;
			print(_animatorController.IsCrouching);
		}
	}

	//======================================================================| Unity Methods

	private void Awake() {
		InGameManager.Instance.Player = this;
		_rigidbody = GetComponent<Rigidbody>();
		_animatorController = GetComponent<EntityAnimatorController>();
		_cameraHolder = GetComponentInChildren<PlayerCameraHolder>();
	}

	private void Start() {
		_previousPosition = transform.position;
		_animatorController.InitializeSpeeds(
			_crouchingSpeed,
			_walkingSpeed,
			_sprintingSpeed
		);
	}

	//======================================================================| Methods

	private void Update() {

		if (Input.GetKeyDown(KeyCode.C)) IsCrouching ^= true;
		IsSprinting = Input.GetKey(KeyCode.LeftShift);

		Vector2 inputDirection = Vector2.zero;
		if (Input.GetKey(KeyCode.W)) inputDirection += Vector2.up;
		if (Input.GetKey(KeyCode.S)) inputDirection += Vector2.down;
		if (Input.GetKey(KeyCode.D)) inputDirection += Vector2.left;
		if (Input.GetKey(KeyCode.A)) inputDirection += Vector2.right;
		inputDirection.Normalize();

		var speed = IsCrouching
			? _crouchingSpeed
			: (IsSprinting
				? _sprintingSpeed
				: _walkingSpeed
			);

		_rigidbody.linearVelocity = (inputDirection * speed).ToVec3();

		var physicalVelocity = transform.position - _previousPosition;
		_animatorController.HorizontalVelocity = physicalVelocity.ToVector2WithoutY();
		//_animatorController.StaringDirection = _cameraHolder.transform.eulerAngles;

	}

}