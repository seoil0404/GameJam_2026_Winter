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
			var player = LayerMask.NameToLayer("Player");
			var enemy = LayerMask.NameToLayer("Enemy");
			
			var dir = Rotation * Vector3.forward;
			result.Add(Pos);
			var pos = Pos;
			
			for(int i = 0; i < pMaxDepth; i++) {
				if (!Physics.SphereCast(pos, 0.04f, dir, out var hit)) {
					//TODO: FIX PROCESS INFINITE RAY
					result.Add(pos + dir * 100);
					return;
				}
				
				pos = hit.point;
				result.Add(pos);

				var wall = hit.collider.gameObject;
				if (wall.layer == glass) {
					pos += 0.3f * dir;
					continue; 
				}

				if (wall.layer == player) {
					if (InGameManager.Instance.Player.IsDead || InGameManager.Instance.Player.IsSused) {
						result[^1] += dir * 100;
					}
					else
						FindDyable(wall.transform).Kill();
					return;
				}
				if (wall.layer == enemy) {
					FindDyable(wall.transform).Kill();
					return;
				}
				if (wall.layer != mirror) return;

				dir *= -1;
				var axis = wall.transform.rotation * Vector3.forward;
				dir = Quaternion.AngleAxis(180, axis) * dir;
			}
			
			return;
		}

		public DyableBase FindDyable(Transform pT) {
			if (pT.TryGetComponent<DyableBase>(out var compo))
				return compo;
			return FindDyable(pT.parent);
		}
		
		public List<Vector3> Simulate(int pMaxDepth = 30) {
			List<Vector3> result = new();
			Simulate(result, pMaxDepth);
			return result;
		}
	}
}