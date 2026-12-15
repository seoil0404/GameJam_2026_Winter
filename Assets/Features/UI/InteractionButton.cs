using Extension;
using UnityEngine;

namespace Features.UI {
	public class InteractionButton: MonoBehaviour {
		[SerializeField] private GameObject _infoShower;

		public void Show(bool pValue) {
			_infoShower.SetActive(pValue);
		}
	}
}