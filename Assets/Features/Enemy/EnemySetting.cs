using UnityEngine;

namespace Entity {
	[CreateAssetMenu(menuName = "EnemySetting")]
	public class EnemySetting: ScriptableObject {
		[field:SerializeField] public float DebutReactionRange { get;  set; } = 5f;
		[field:SerializeField] public float ViewRange { get; private set; }= 7f;
		[field:SerializeField] public float OutRange { get; private set; }= 2.5f;
		[field:SerializeField] public float ViewAngle { get; private set; }= 30f;
		[field:SerializeField] public float ViewHeight { get; private set; }= 2.2f;
		[field:SerializeField] public float DebutDescreaseDelay { get; private set; }= 2f;
		[field:SerializeField] public float DebutDescreaseSpeed { get; private set; }= 0.15f;
		[field:SerializeField] public float ReactionDuration { get; private set; }= 0.15f;
		[field:SerializeField] public AnimationCurve ReactionHeadGraph { get; private set; }
	}
}