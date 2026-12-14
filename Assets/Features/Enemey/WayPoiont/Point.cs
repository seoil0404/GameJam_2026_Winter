using System;
using System.Collections.Generic;
using UnityEngine;

namespace Entity.WayPoiont {
	[Serializable]
	public enum PointType{
		Way,
		Stay
	}
	
	public class Point : MonoBehaviour {
		private IReadOnlyDictionary<PointType, Color> _pointColor = new Dictionary<PointType, Color>() {
			{ PointType.Way, Color.cornflowerBlue },
			{ PointType.Stay, Color.softRed },
		};


		private void OnDrawGizmos() {
			//Draw
			
		}
	}
}