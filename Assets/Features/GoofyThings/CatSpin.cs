using Features.Laser;
using UnityEngine;

public class CatSpin : MonoBehaviour {

	Vector3 _position;

	public float _upDown = 0.3f;
	public float _upDownSpeed = 5f;
	public float _speed = 200f;

	private void Start() {
		_position = transform.position;
	}

	private void Update() {
		
		transform.position = _position + Vector3.up * Mathf.Sin(Time.time * _upDownSpeed) * _upDown;
		transform.Rotate(0, _speed * Time.deltaTime, 0);
		var render = GetComponentInChildren<LineRenderer>();
		var laser = new Laser(transform);
		laser.Pos += Vector3.up * 0.719f;
		var temp = laser.Simulate(10).ToArray();
		render.SetPositions(temp);
		render.positionCount = temp.Length;

	}

}
