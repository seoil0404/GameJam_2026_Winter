using UnityEngine;
using UnityEngine.UI;

namespace Features.UI {
	public class Serif: MonoBehaviour {
		[SerializeField] private Text _text;

		public void Set(string pPerson, Color pColor, string pContext) {
			
			var c = ((int)(pColor.r * 255)).ToString("x02");
			c += ((int)(pColor.g * 255)).ToString("x02");
			c += ((int)(pColor.b * 255)).ToString("x02");
			_text.text = $"<color={c}>{pPerson}</color>: {pContext}";
		}
	}
}