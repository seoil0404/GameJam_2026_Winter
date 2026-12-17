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
		if (!Player.KillBySus()) return;
		StartCoroutine(Detect());
	}

	private IEnumerator Detect() {
		yield return new WaitForSeconds(3f);
		SceneController.LoadScene(SceneController.CurrentScene);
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