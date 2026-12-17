using Features.UI;
using UnityEngine;

namespace Features.GameManagement {
	public class StageObserver: MonoBehaviour {

		[SerializeField] private SerifData _message;
		[SerializeField] private int _stage;
		private void OnTriggerEnter(Collider other)
		{
			if (other.gameObject.GetComponentInChildren<Player>() != null)
				StageUpdator.InStage(_stage, _message);
		}
	}
}