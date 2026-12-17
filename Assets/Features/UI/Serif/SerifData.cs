using UnityEngine;

namespace Features.UI {
	[CreateAssetMenu(menuName = "Serif")]
	public class SerifData:ScriptableObject {
		[field: SerializeField] public string Context { get; private set; }
		[field: SerializeField] public SoundId Clip { get; private set; }
		[field: SerializeField] public float Duration { get; private set; }
	}
}