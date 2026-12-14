using System;
using System.Collections.Generic;
using UnityEngine;

namespace Entity {
	
	[Serializable]
	public enum PointType{
		Way,
		Stay
	}
	
	public class Point : MonoBehaviour {
		
		private const float _radius = 0.1f;
		private static readonly IReadOnlyDictionary<PointType, Color> _pointColor = new Dictionary<PointType, Color>() {
			{ PointType.Way, Color.deepSkyBlue },
			{ PointType.Stay, Color.softRed },
		};
		[field: SerializeField] public PointType Type { get; private set; }

		private void OnDrawGizmos() {
			
			if (!_pointColor.TryGetValue(Type, out var value))
				value = Color.gray3;
			
			Gizmos.color = value;
			Gizmos.DrawSphere(transform.position, _radius);
		}
	}
}