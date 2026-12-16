using System;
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
			render.textureMode = LineTextureMode.Tile;
			render.textureScale = Vector2.one;
			render.positionCount = temp.Length;
		}

		private void Update() {
			Vim(30);
		}
	}
}