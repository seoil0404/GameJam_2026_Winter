using Extension;
using Features.UI;
using System.Collections;
using UnityEngine;

public class InGameManager : MonoSingleton<InGameManager> {
	protected override bool IsNarrowSingleton => true;
	public Player Player { get; set; }

	public void GameOver() {
		UIManager.Instance.ClickToRestart.gameObject.SetActive(true);
	}

	public void OnDetected() {
		InGameManager.Instance.Player.KillBySus();
		AudioManager.PlaySfx(SoundId.Detected);
		StartCoroutine(Detect());
	}

	private IEnumerator Detect() {
		yield return null;
	}

	private void Start() {
		AudioManager.PlayBgm(SoundId.Ambient);
		AudioManager.PlayBgm(SoundId.Bgm);
	}

	private void Update() {
		if (Player.IsDead) {
			if (Input.GetKeyDown(KeyCode.Mouse0)) {
				SceneController.LoadScene(SceneController.CurrentScene);
			}
		}
	}

}