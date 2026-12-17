using System.Collections.Generic;
using UnityEngine;

namespace Features.Laser {
	[RequireComponent(typeof(LineRenderer))]
	public class JijiLaser: MonoBehaviour {
		[SerializeField] private Transform _rotation;
		[SerializeField] private GameObject _edgeEffectPrefab;


		private List<GameObject> _edgeEffects = new();
		
		private LineRenderer _lineRenderer;
		private List<Vector3> _edges = new();
		private Laser _laser;
		
		private void Awake() {
			_lineRenderer = GetComponent<LineRenderer>();
			_laser = new(transform);
		}

		private void Update() {
			UpdateLaser();
		}

		private void OnDisable() {
			foreach (var effect in _edgeEffects) {
				Destroy(effect);
			}
		}

		private void UpdateLaser() {

			_laser.Pos = transform.position;
			_laser.Rotation = _rotation.rotation;
			_laser.Simulate(_edges);

			_lineRenderer.positionCount = _edges.Count;

			_lineRenderer.SetPositions(_edges.ToArray());
			_lineRenderer.positionCount = _edges.Count;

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
}