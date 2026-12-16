using System.Collections.Generic;
using UnityEngine;

namespace Features.Laser {
	public class Laser {
		public Vector3 Pos { get; set; }
		public Quaternion Rotation { get; set; }
		
		public Laser(Transform pTransform) : this(pTransform.position, pTransform.rotation){}

		public Laser(Vector3 pPos, Quaternion pRotation) {
			Pos = pPos;
			Rotation = pRotation;
		}

		public List<Vector3> Simulate(int pMaxDepth = 30) {
			var mirror = LayerMask.NameToLayer("Mirror");
			
			var dir = Rotation * Vector3.forward;
			var result = new List<Vector3>();
			result.Add(Pos);
			var pos = Pos;
			
			for(int i = 0; i < pMaxDepth; i++) {
				if (!Physics.Raycast(pos, dir, out var hit)) {
					//TODO: FIX PROCESS INFINITE RAY
					result.Add(pos + dir * 100);
					return result;
				}
				
				pos = hit.point;
				result.Add(pos);

				var wall = hit.collider.gameObject;
				if (wall.layer != mirror) return result;

				dir *= -1;
				var axis = wall.transform.rotation * Vector3.forward;
				dir = Quaternion.AngleAxis(180, axis) * dir;
			}
			
			return result;
		}
	}
}