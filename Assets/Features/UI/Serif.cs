using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Features.UI {
	public class Serif: MonoBehaviour {
		[SerializeField] private Text _text;
		[SerializeField] private Text _textShadow;
		[SerializeField] private string _prefix = "<size=45><color=#eb98b0>Jessica</color></size>\n";
		[SerializeField] private string _prefixShadow = "<size=45>Jessica</size>\n";
		private bool _isPlaying;
		private Queue<SerifData> _req = new();

		public void Request(SerifData pData) {
			_req.Enqueue(pData);
		}
		
		public void Set(SerifData pData) {
			if (_isPlaying) return;
			
			_text.text = (_prefix + pData.Context)
				.Replace("\\n", "\n");
			_textShadow.text = (_prefixShadow + pData.Context)
				.Replace("\\n", "\n");
			
			_isPlaying = true;
			StartCoroutine(Wait(pData.Duration));
			AudioManager.PlaySfx(pData.Clip);
		}

		private IEnumerator Wait(float pDuration) {
			yield return new WaitForSeconds(pDuration);
			_text.text = "";
			_textShadow.text = "";
			_isPlaying = false;
		}

		private void Update() {
			if (_req.Count <= 0) return;
			if (_isPlaying) return;
			Set(_req.Dequeue());
		}
	}
}