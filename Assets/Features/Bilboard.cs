using System;
using UnityEngine;

namespace Features {
	public class Bilboard: MonoBehaviour {
		private void Update() {
			var diff = (Camera.main!.transform.position - transform.position).normalized;
			transform.rotation = Quaternion.LookRotation(diff);
		}
	}
}