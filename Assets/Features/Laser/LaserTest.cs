using Extension.Test;
using UnityEngine;

namespace Features.Laser {
	[RequireComponent(typeof(LineRenderer))]
	public class LaserTest: MonoBehaviour {

		[TestMethod]
		private void Vim(int pDetail = 10) {
			var render = GetComponent<LineRenderer>();
			var laser = new Laser(transform);
			var temp = laser.Simulate(pDetail).ToArray();
			render.SetPositions(temp);
			render.positionCount = temp.Length;
		}
	}
}