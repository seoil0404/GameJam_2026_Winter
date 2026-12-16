using System.Collections.Generic;
using Features.Dying;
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

		// 리스트 있는거 받아서 거따 체우는걸로 바꿈
		// 원래껀 아래에 레핑해놓음
		public void Simulate(IList<Vector3> result, int pMaxDepth = 30) {

			if (result == null) return;
			result.Clear();

			var mirror = LayerMask.NameToLayer("Mirror");
			var glass = LayerMask.NameToLayer("Glass");
			
			var dir = Rotation * Vector3.forward;
			result.Add(Pos);
			var pos = Pos;
			
			for(int i = 0; i < pMaxDepth; i++) {
				if (!Physics.Raycast(pos, dir, out var hit)) {
					//TODO: FIX PROCESS INFINITE RAY
					result.Add(pos + dir * 100);
					return;
				}
				
				pos = hit.point;
				result.Add(pos);

				var wall = hit.collider.gameObject;
				if (wall.TryGetComponent<DyableBase>(out var entity)) {
					entity.Kill();
					return;
				}
				if (wall.layer == glass) {
					pos += 0.3f * dir;
					continue; 
				}
				if (wall.layer != mirror) return;

				dir *= -1;
				var axis = wall.transform.rotation * Vector3.forward;
				dir = Quaternion.AngleAxis(180, axis) * dir;
			}
			
			return;
		}

		public List<Vector3> Simulate(int pMaxDepth = 30) {
			List<Vector3> result = new();
			Simulate(result, pMaxDepth);
			return result;
		}
	}
}