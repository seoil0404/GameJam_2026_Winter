using UnityEngine;

public class PlayerAnimatorController : MonoBehaviour {

	//======================================================================| Fields

	[SerializeField]
	private Animator _targetAnimator;

	[SerializeField]
	private float _runningSpeed;

	//======================================================================| Properties

	public Vector3 StaringDirection { get; set; } = Vector3.forward;
	public Vector2 HorizontalVelocity { get; set; } = Vector2.zero;
	public float VerticalVelocity { get; set; } = 0f;

	//======================================================================| Unity Methods

	private void Start() {
		_targetAnimator.applyRootMotion = false;
		_targetAnimator.animatePhysics = false;
	}

	private void Update() {
		
		var horizontalDirection = HorizontalVelocity.normalized;
		var horizontalSpeed = HorizontalVelocity.magnitude;
		
		var staringXZ = StaringDirection.ToVector2WithoutY().normalized;
		

	}

}
