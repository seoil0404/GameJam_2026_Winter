using System.Collections;
using Extension.Test;
using UnityEngine;

namespace Entity {
	public class Find:MonoBehaviour {
		private Vector3 _size = Vector3.one * 0.5f;
		[SerializeField] private float _duration = 0.6f;
		
		
		[TestMethod]
		public void Animation() {
			StartCoroutine(Animation(_duration));
		}

		private IEnumerator Animation(float pDuration) {
			var t = 0f;
			while (t < pDuration) {
				yield return null;
				t += Time.deltaTime;
				transform.localScale = _size * Ease(t / pDuration);
			}
			transform.localScale = _size;
		}

		private float Ease(float x) {
			const float c1 = 1.70158f;
			const float c3 = c1 + 1;
			return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);	
		}
		
	}
}