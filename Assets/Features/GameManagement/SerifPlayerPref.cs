using Features.UI;
using UnityEngine;

namespace Features.GameManagement {
	public class SerifPlayerPref: MonoBehaviour {
		[SerializeField] private SerifData[] _datas;

		public void Init() {
			foreach (var data in _datas) {
				PlayerPrefs.SetInt(data.name, 0);
			}
			PlayerPrefs.SetInt("InteractTutorial", 0);
		}
	}
}