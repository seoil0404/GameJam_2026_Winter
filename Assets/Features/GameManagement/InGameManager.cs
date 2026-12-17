using Extension;
using Features.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class InGameManager : MonoSingleton<InGameManager> {
	protected override bool IsNarrowSingleton => true;
	public Player Player { get; set; }

	public void GameOver() {
	
		UIManager.Instance.ClickToRestart.gameObject.SetActive(true);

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