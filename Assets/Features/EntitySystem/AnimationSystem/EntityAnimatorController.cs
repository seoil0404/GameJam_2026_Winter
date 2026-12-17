
using UnityEngine;

[DefaultExecutionOrder(100)]
public class EntityAnimatorController : MonoBehaviour {

	//======================================================================| Fields

	private static readonly int _directionXHash = Animator.StringToHash("DirectionX");
	private static readonly int _directionZHash = Animator.StringToHash("DirectionZ");
	private static readonly int _walkingHash = Animator.StringToHash("Walking");
	private static readonly int _sprintingHash = Animator.StringToHash("Sprinting");
	private static readonly int _crouchingHash = Animator.StringToHash("Crouching");
	private static readonly int _jumpHash = Animator.StringToHash("Jump");
	private static readonly int _onGroundHash = Animator.StringToHash("OnGround");
	private static readonly int _dropHash = Animator.StringToHash("Drop");

	[SerializeField]
	private Animator _targetAnimator;

	[SerializeField, Min(0f)]
	private float _standToWalkingDuration = 0.25f;

	[SerializeField, Min(0f)]
	private float _walkingToSprintingDuration = 0.25f;

	[SerializeField, Min(0f)]
	private float _crouchingDownDuration = 0.7f;

	[SerializeField, Min(0f)]
	private float _crouchingUpDuration = 0.4f;

	[SerializeField, Min(0f)]
	private float _movementThreshold = 0.01f;

	[SerializeField, Min(0f)]
	private float _directionTransitionDuration = 0.15f;

	[SerializeField, Min(0f)]
	private float _groundLostDelay = 0.08f;

	private float _currentWalkingFactor;
	private float _currentSprintingFactor;
	private float _currentCrouchingFactor;
	private float _ungroundedDuration;

	private bool _wasOnGround = true;

	private Vector2 _currentDirection = Vector2.zero;

	//======================================================================| Properties

	public Vector2 HorizontalVelocity { get; set; }
	public Vector3 StaringDirection { get; set; } = Vector3.forward;

	public bool IsCrouching { get; set; }
	public bool IsOnGround { get; set; } = true;

	public float CrouchingSpeed { get; private set; }
	public float WalkingSpeed { get; private set; }
	public float SprintingSpeed { get; private set; }

	public float Sprinting => _targetAnimator.GetFloat(_sprintingHash);
	public Animator TargetAnimator => _targetAnimator;

	//======================================================================| Unity Methods

	private void Awake() {

		if (_targetAnimator == null)
			_targetAnimator = GetComponentInChildren<Animator>();

		if (_targetAnimator == null) {
			Debug.LogError("Animator not found.", this);
			enabled = false;
			return;
		}

		_targetAnimator.applyRootMotion = false;
		_targetAnimator.animatePhysics = false;
		_targetAnimator.updateMode = AnimatorUpdateMode.Normal;

		_targetAnimator.SetBool(_onGroundHash, true);
		_targetAnimator.ResetTrigger(_jumpHash);
		_targetAnimator.ResetTrigger(_dropHash);

	}

	private void Update() {
		UpdateDirection();
		UpdateMovementStatus();
		UpdateCrouchingStatus();
		UpdateFlyingStatus();
	}

	//======================================================================| Methods

	public void InitializeSpeeds(
		float crouchingSpeed,
		float walkingSpeed,
		float sprintingSpeed
	) {
		CrouchingSpeed = crouchingSpeed;
		WalkingSpeed = walkingSpeed;
		SprintingSpeed = sprintingSpeed;
	}

	private void UpdateDirection() {

		var targetDirection =
			HorizontalVelocity.sqrMagnitude > _movementThreshold * _movementThreshold
				? HorizontalVelocity.normalized
				: Vector2.zero;

		_currentDirection = _directionTransitionDuration <= 0f
			? targetDirection
			: Vector2.MoveTowards(
				_currentDirection,
				targetDirection,
				Time.deltaTime / _directionTransitionDuration
			);

		_targetAnimator.SetFloat(_directionXHash, _currentDirection.x);
		_targetAnimator.SetFloat(_directionZHash, _currentDirection.y);

	}

	private void UpdateMovementStatus() {

		var horizontalSpeed = HorizontalVelocity.magnitude;

		if (horizontalSpeed < _movementThreshold)
			horizontalSpeed = 0f;

		var targetWalkingSpeed = IsCrouching
			? CrouchingSpeed
			: WalkingSpeed;

		var walkingFactor = Mathf.InverseLerp(
			0f,
			targetWalkingSpeed * 0.98f,
			horizontalSpeed
		);

		var maximumSprintingSpeed = SprintingSpeed * 0.98f;

		var sprintingFactor = IsCrouching || maximumSprintingSpeed <= WalkingSpeed
			? 0f
			: Mathf.InverseLerp(
				WalkingSpeed,
				maximumSprintingSpeed,
				horizontalSpeed
			);

		_currentWalkingFactor = MoveFactor(
			_currentWalkingFactor,
			walkingFactor,
			_standToWalkingDuration
		);

		_currentSprintingFactor = MoveFactor(
			_currentSprintingFactor,
			sprintingFactor,
			_walkingToSprintingDuration
		);

		_targetAnimator.SetFloat(_walkingHash, _currentWalkingFactor);
		_targetAnimator.SetFloat(_sprintingHash, _currentSprintingFactor);

	}

	private void UpdateCrouchingStatus() {

		var crouchingFactor = IsCrouching ? 1f : 0f;

		var duration = IsCrouching
			? _crouchingDownDuration
			: _crouchingUpDuration;

		_currentCrouchingFactor = MoveFactor(
			_currentCrouchingFactor,
			crouchingFactor,
			duration
		);

		_targetAnimator.SetFloat(
			_crouchingHash,
			_currentCrouchingFactor
		);

	}

	private void UpdateFlyingStatus() {

		if (IsOnGround) {

			_ungroundedDuration = 0f;

			if (!_wasOnGround)
				_targetAnimator.ResetTrigger(_jumpHash);

			_wasOnGround = true;

			_targetAnimator.ResetTrigger(_dropHash);

		} else if (_wasOnGround) {

			_ungroundedDuration += Time.deltaTime;

			if (_ungroundedDuration >= _groundLostDelay) {

				_wasOnGround = false;

				_targetAnimator.ResetTrigger(_jumpHash);
				_targetAnimator.SetTrigger(_dropHash);

			}

		}

		_targetAnimator.SetBool(_onGroundHash, _wasOnGround);

	}

	private static float MoveFactor(float current, float target, float duration) {

		if (duration <= 0f)
			return target;

		return Mathf.MoveTowards(
			current,
			target,
			Time.deltaTime / duration
		);

	}

	public void Jump() {

		_wasOnGround = false;
		_ungroundedDuration = 0f;

		_targetAnimator.ResetTrigger(_dropHash);
		_targetAnimator.SetBool(_onGroundHash, false);
		_targetAnimator.SetTrigger(_jumpHash);

	}

	public void Surprise() {
		_targetAnimator.SetTrigger("Surprised");
	}

}
