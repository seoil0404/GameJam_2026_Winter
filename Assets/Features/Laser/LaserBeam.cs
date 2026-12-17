using Features.Laser;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserBeam : MonoBehaviour {
	
	//======================================================================| Fields

	[SerializeField]
	private Vector3 _offset;

	[SerializeField]
	private GameObject _edgeEffectPrefab;

	private LineRenderer _lineRenderer;

	private List<Vector3> _edges = new();
	private List<GameObject> _edgeEffects = new();

	//======================================================================| Unity Methods

	private void Awake() {
		_lineRenderer = GetComponent<LineRenderer>();
	}

	private void FixedUpdate() {
		UpdateLaser();
	}

	private void OnDrawGizmos() {

		var previousColor = Gizmos.color;
		Gizmos.color = Color.limeGreen;

		Gizmos.DrawLine(
			transform.position + transform.rotation * _offset,
			transform.position + transform.rotation * _offset + transform.forward * 2f
		);

		Gizmos.color = previousColor;
		
	}

	private void OnDestroy() => OnDisable();
	private void OnDisable() {
		foreach (var obj in _edgeEffects) {
			print(obj);
			Destroy(obj);
		}
	}

	//======================================================================| Methods

	private void UpdateLaser() {

		Laser laser = new(transform);
		laser.Pos += transform.rotation * _offset;
		laser.Simulate(_edges);

		_lineRenderer.positionCount = _edges.Count;

		foreach (var (index, edge) in _edges.Select((e, i) => (i, e))) {
			_lineRenderer.SetPosition(index, edge);
		}

		while (_edgeEffects.Count > _edges.Count - 1) {
			Destroy(_edgeEffects[^1]);
			_edgeEffects.RemoveAt(_edgeEffects.Count - 1);
		}

		while (_edgeEffects.Count < _edges.Count - 1) {
			var effect = Instantiate(_edgeEffectPrefab);
			_edgeEffects.Add(effect);
		}

		for (int i = 0; i < _edges.Count - 1; i++) {
			_edgeEffects[i].transform.position = _edges[i + 1];
		}

	}

}