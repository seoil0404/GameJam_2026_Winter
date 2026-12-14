namespace Entity {
	public record Stay(float Duration, float Time) {
		public bool IsEnd => Duration + Time <= UnityEngine.Time.time;
	}
}