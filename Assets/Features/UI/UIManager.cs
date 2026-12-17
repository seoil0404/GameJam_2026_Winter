using Extension;
using UnityEngine;
using UnityEngine.UI;

namespace Features.UI {
	public class UIManager: MonoSingleton<UIManager> {
		protected override bool IsNarrowSingleton => true;
		[field: SerializeField] public InteractionButton Interaction { get; private set; }
		[field: SerializeField] public Serif Serif { get; private set; }
		[field: SerializeField] public AimController Aim { get; private set; }
		[field: SerializeField] public Text ClickToRestart { get; private set; }
	}
}