using System.Collections.Generic;
using UnityEngine;

namespace Entity {
	public class EnemyBase : MonoBehaviour {
		[SerializeField] private List<Point> _points;
		private bool _increase = true;
		private int _idx = 0;
		
	}
}