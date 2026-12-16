using UnityEngine;

namespace Features.UI {
	[CreateAssetMenu(menuName = "Serif")]
	public class SerifData:ScriptableObject {
		[field: SerializeField] public AudioClip Clip { get; private set; }
	}
}