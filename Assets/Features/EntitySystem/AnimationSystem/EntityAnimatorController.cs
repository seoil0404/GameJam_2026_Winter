using UnityEngine;

public class EntityAnimatorController : MonoBehaviour {

	//======================================================================| Fields

	[SerializeField]
	private Animator _targetAnimator;

	[SerializeField]
	private float _standToWalkingDuration = 0.25f;

	[SerializeField]
	private float _walkingToSprintingDuration = 0.25f;

	[SerializeField]
	private float _crouchingDownDuration = 0.2f;

	[SerializeField]
	private float _crouchingUpDuration = 0.15f;

	private float _currentWalkingFactor;
	private float _currentSprintingFactor;
	private float _currentCrouchingFactor;

	//======================================================================| Properties

	/// <summary>
	/// (X, Y, Z) => (X, Z)
	/// </summary>
	public Vector2 HorizontalVelocity { get; set; } = Vector2.zero;
	public Vector3 StaringDirection { get; set; } = Vector3.forward;
	public bool IsCrouching { get; set; } = false;

	[field: SerializeField]
	public float CrouchingSpeed { get; set; }

	[field: SerializeField]
	public float WalkingSpeed { get; set; }

	[field: SerializeField]
	public float SprintingSpeed { get; set; }

	//======================================================================| Unity Methods

	private void Start() {
		_targetAnimator.applyRootMotion = false;
		_targetAnimator.animatePhysics = false;
	}

	private void Update() {
		UpdateDirection();
		UpdateMovementStatus();
		UpdateCrouchingStatus();
	}

	//======================================================================| Methods

	public void InitializeSpeeds(float crouchingSpeed, float walkingSpeed, float sprintingSpeed) {
		CrouchingSpeed = crouchingSpeed;
		WalkingSpeed = walkingSpeed;
		SprintingSpeed = sprintingSpeed;
	}

	private void UpdateDirection() {
			
		var horizontalDirection = HorizontalVelocity.normalized;
		
		_targetAnimator.SetFloat(Animator.StringToHash("DirectionX"), horizontalDirection.x);
		_targetAnimator.SetFloat(Animator.StringToHash("DirectionZ"), horizontalDirection.y);

	}

	private void UpdateMovementStatus() {

		var horizontalSpeed = HorizontalVelocity.magnitude;

		var walkingSpeed = Mathf.InverseLerp(
			0f,
			IsCrouching ? CrouchingSpeed : WalkingSpeed,
			horizontalSpeed
		);

		var sprintingSpeed = Mathf.InverseLerp(
			WalkingSpeed,
			SprintingSpeed,
			horizontalSpeed
		);

		_currentWalkingFactor = Mathf.MoveTowards(
			_currentWalkingFactor,
			walkingSpeed,
			Time.deltaTime / _standToWalkingDuration
		);

		_currentSprintingFactor = Mathf.MoveTowards(
			_currentSprintingFactor,
			sprintingSpeed,
			Time.deltaTime / _walkingToSprintingDuration
		);

		_targetAnimator.SetFloat(Animator.StringToHash("Walking"), _currentWalkingFactor);
		_targetAnimator.SetFloat(Animator.StringToHash("Sprinting"), _currentSprintingFactor);

	}

	private void UpdateCrouchingStatus() {

		var crouching = IsCrouching ? 1f : 0f;
		
		_currentCrouchingFactor = Mathf.MoveTowards(
			_currentCrouchingFactor,
			crouching,
			Time.deltaTime / (_currentCrouchingFactor < crouching
				? _crouchingDownDuration
				: _crouchingUpDuration
			)
		);

		_targetAnimator.SetFloat(Animator.StringToHash("Crouching"), _currentCrouchingFactor);

	}

}
