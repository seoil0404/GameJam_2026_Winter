using Features.UI;
using UnityEngine;

namespace Features.GameManagement {
	public class StageObserver: MonoBehaviour {

		[SerializeField] private SerifData _message;
		private void OnTriggerEnter(Collider other)
		{
			if (other.gameObject.GetComponentInChildren<Player>() != null) {
				if (PlayerPrefs.GetInt(_message.name) != 0) return;
				PlayerPrefs.SetInt(_message.name, 1);
				UIManager.Instance.Serif.Set(_message);
			}
		}
	}
}