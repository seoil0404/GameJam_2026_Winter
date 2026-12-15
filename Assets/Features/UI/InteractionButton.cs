using Extension;
using UnityEngine;

namespace Features.UI {
	public class InteractionButton: MonoSingleton<InteractionButton> {
		protected override bool IsNarrowSingleton => true;
		[SerializeField] private GameObject _infoShower;

		public void Show(bool pValue) {
			_infoShower.SetActive(pValue);
		}
	}
}