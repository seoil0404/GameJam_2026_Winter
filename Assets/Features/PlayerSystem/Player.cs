using Features.Dying;
using Features.UI;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(EntityAnimatorController))]
public class Player : DyableBase {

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

	[SerializeField]
	private LayerMask _groundLayerMask = ~0;

	[SerializeField, Min(0.05f)]
	private float _groundCheckDistance = 0.2f;

	[SerializeField, Range(0f, 89f)]
	private float _maximumGroundAngle = 60f;

	[SerializeField, Min(0f)]
	private float _moveOnAirSpeed = 3f;

	[SerializeField]
	private DyingEffect _dyingEffect;

	[SerializeField] 
	private SerifData[] _dyingSerif;
	
	[SerializeField]
	private float _cameraShakeDuration;

	[SerializeField]
	private float _cameraShakeForce;

	private readonly RaycastHit[] _groundHits = new RaycastHit[16];

	private Rigidbody _rigidbody;
	private CapsuleCollider _collider;
	private PlayerCameraHolder _cameraHolder;
	private PlayerTPCameraHolder _tpCameraHolder;
	private EntityAnimatorController _animatorController;

	private Vector2 _inputDirection;
	private Vector3 _previousPosition;

	private bool _jumpRequested;
	private bool _isJumpAscending;

	private float _yaw;

	//======================================================================| Properties

	public bool IsSprinting { get; private set; }
	public bool IsOnGround { get; private set; }

	public bool IsCrouching {
		get => _animatorController.IsCrouching;
		private set => _animatorController.IsCrouching = value;
	}

	public bool IsDead { get; private set; } = false;
	public bool IsSused { get; private set; } = false;

	public Vector3 PhysicalVelocity { get; private set; }
	public EntityAnimatorController AnimatorController => _animatorController;

	//======================================================================| Unity Methods

	private void Awake() {

		InGameManager.Instance.Player = this;
		GetComponent<PlayerRagdoll>().Owner = this;

		_collider = GetComponent<CapsuleCollider>();
		_rigidbody = GetComponent<Rigidbody>();
		_tpCameraHolder = GetComponentInChildren<PlayerTPCameraHolder>();
		_cameraHolder = GetComponentInChildren<PlayerCameraHolder>();
		_animatorController = GetComponent<EntityAnimatorController>();
		_cameraHolder.Owner = this;

	}

	private void Start() {

		_cameraHolder.SetCamera(true);
		_tpCameraHolder.SetCamera(false);

		_animatorController.InitializeSpeeds(
			_crouchingSpeed,
			_walkingSpeed,
			_sprintingSpeed
		);

		_yaw = _rigidbody.rotation.eulerAngles.y;
		_previousPosition = _rigidbody.position;

		IsOnGround = CheckGround();
		_animatorController.IsOnGround = IsOnGround;

	}

	private void Update() {
		HorizontalCameraMovement();
		UpdateInput();
		_cameraHolder.Sprinting = _animatorController.Sprinting;
	}

	private void FixedUpdate() {
		UpdatePhysicalVelocity();
		UpdateMovement();
		UpdateFlying();
	}

	//======================================================================| Methods

	private void UpdateInput() {

		if (IsDead || IsSused) {
			_inputDirection = Vector2.zero;
			_jumpRequested = false;
			IsCrouching = false;
			return;
		}

		if (Input.GetKeyDown(KeyCode.C))
			IsCrouching = !IsCrouching;

		if (Input.GetKeyDown(KeyCode.Space)) {

			if (IsCrouching)
				IsCrouching = false;
			else
				_jumpRequested = true;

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

		var velocity = _rigidbody.linearVelocity;
		var targetVelocity = direction * speed;

		if (!IsOnGround) {

			var factor = 1f - Mathf.Exp(
				-_moveOnAirSpeed * Time.fixedDeltaTime
			);

			targetVelocity.x = Mathf.Lerp(
				velocity.x,
				targetVelocity.x,
				factor
			);

			targetVelocity.z = Mathf.Lerp(
				velocity.z,
				targetVelocity.z,
				factor
			);

		}

		targetVelocity.y = velocity.y;

		_rigidbody.linearVelocity = targetVelocity;

	}

	private bool CheckGround() {

		var bounds = _collider.bounds;
		var radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.9f;

		var origin = bounds.center;
		origin.y = bounds.min.y + radius + 0.05f;

		var count = Physics.SphereCastNonAlloc(
			origin,
			radius,
			Vector3.down,
			_groundHits,
			_groundCheckDistance,
			_groundLayerMask,
			QueryTriggerInteraction.Ignore
		);

		var minimumNormalY = Mathf.Cos(
			_maximumGroundAngle * Mathf.Deg2Rad
		);

		for (var i = 0; i < count; i++) {

			var hit = _groundHits[i];

			if (hit.collider.attachedRigidbody == _rigidbody)
				continue;

			if (hit.distance <= 0f)
				continue;

			if (hit.normal.y < minimumNormalY)
				continue;

			return true;

		}

		return false;

	}

	private void UpdateFlying() {

		if (_isJumpAscending && _rigidbody.linearVelocity.y <= 0f)
			_isJumpAscending = false;

		IsOnGround = !_isJumpAscending && CheckGround();

		if (_jumpRequested && IsOnGround && !IsCrouching)
			Jump();

		_jumpRequested = false;

		_animatorController.IsOnGround = IsOnGround;

	}

	private void Jump() {
		_isJumpAscending = true;
		IsOnGround = false;

		_animatorController.Jump();
		_rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
	}

	private void HorizontalCameraMovement() {
		if (IsDead || IsSused) return;
		_yaw += Input.GetAxisRaw("Mouse X") * _cameraHolder.CameraSpeed;
		_yaw = Mathf.Repeat(_yaw, 360f);
	}

	private void DyingSerif() =>
		UIManager.Instance.Serif.Set(_dyingSerif[Random.Range(0, _dyingSerif.Length)]);
	
	public bool KillBySus() {

		if (IsDead || IsSused) return false;
		IsSused = true;

		AudioManager.PlaySfx(SoundId.Detected);

		return true;

	}

	public override void Kill() {

		if (IsDead || IsSused) return;
		IsDead = true;
		
		DyingSerif();
		
		Instantiate(_dyingEffect, transform.position, Quaternion.identity);
		GetComponent<PlayerRagdoll>().SetRagdoll(true);

		_cameraHolder.SetCamera(false);
		_tpCameraHolder.SetCamera(true);

		InGameManager.Instance.GameOver();

		StartCoroutine(CameraShake());
		IEnumerator CameraShake() {

			var effects = GetComponentsInChildren<CinemachineBasicMultiChannelPerlin>();

			float duration = _cameraShakeDuration;

			while (duration > 0f) {

				float factor = duration / _cameraShakeDuration;

				foreach (var effect in effects) {
					effect.AmplitudeGain = _cameraShakeForce * factor;
				}

				duration -= Time.deltaTime;
				yield return null;

			}

			foreach (var effect in effects) {
				effect.AmplitudeGain = 0f;
			}

}

	}

}
