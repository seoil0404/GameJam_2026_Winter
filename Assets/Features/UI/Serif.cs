using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Features.UI {
	public class Serif: MonoBehaviour {
		[SerializeField] private Text _text;
		[SerializeField] private string _prefix = "<color=#eb98b0>Jessica</color>\\n";
		private bool _isPlaying;

		public void Set(SerifData pData) {
			if (_isPlaying) return;
			
			_text.text = (_prefix + pData.Context)
				.Replace("\\n", "\n");
			
			_isPlaying = true;
			StartCoroutine(Wait(pData.Duration));
			AudioManager.PlaySfx(pData.Clip);
		}

		private IEnumerator Wait(float pDuration) {
			yield return new WaitForSeconds(pDuration);
			_text.text = "";
			_isPlaying = false;
		}
	}
}