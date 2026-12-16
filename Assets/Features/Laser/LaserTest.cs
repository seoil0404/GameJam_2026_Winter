using Extension.Test;
using System.Collections.Generic;
using UnityEngine;

namespace Features.Laser {
	[RequireComponent(typeof(LineRenderer))]
	public class LaserTest: MonoBehaviour {

		public Vector3 offset;
		private List<Vector3> positions = new();

		[TestMethod]
		private void Vim(int pDetail = 10) {
			var render = GetComponent<LineRenderer>();
			var laser = new Laser(transform);
			laser.Pos += offset;
			var temp = laser.Simulate(pDetail).ToArray();
			render.SetPositions(temp);
			render.textureMode = LineTextureMode.Tile;
			render.textureScale = Vector2.one;
			render.positionCount = temp.Length;

			positions.Clear();
			positions.AddRange(temp);

		}

		private void OnDrawGizmos() {
			
			Gizmos.DrawLine(transform.position + offset, transform.position + offset + transform.forward * 2f);

			foreach (var i in positions) {
			Gizmos.DrawSphere(i, 0.1f);
			}

		}

	}
}