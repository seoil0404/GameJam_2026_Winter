using UnityEngine;

public class Player : MonoBehaviour {
	public const float Height = 1.7f;
	public bool IsCrouching => false;

	private void Awake() {
		InGameManager.Instance.Player = this;
	}
}