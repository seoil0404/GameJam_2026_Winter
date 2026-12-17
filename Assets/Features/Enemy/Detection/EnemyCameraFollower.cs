using Unity.Cinemachine;
using UnityEngine;

public class EnemyCameraFollower : MonoBehaviour {

	[SerializeField]
	private Transform _head;

	private CinemachineCamera _camera;

	public bool IsEnabled {
		get => _camera.enabled;
		set => _camera.enabled = value;
	}

	private void Awake() {
		_camera = GetComponent<CinemachineCamera>();
	}

	private void Start() {
		_camera.enabled = false;
	}

	private void LateUpdate() {
		transform.position = _head.position;
	}

}