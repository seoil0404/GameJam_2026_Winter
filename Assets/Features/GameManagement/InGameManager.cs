using Extension;
using Features.UI;

public class InGameManager : MonoSingleton<InGameManager> {
	protected override bool IsNarrowSingleton => true;
	public Player Player { get; set; }

	public void GameOver() {
	
		UIManager.Instance.ClickToRestart.enabled = true;

	}

	private void Start() {
		AudioManager.PlayBgm(SoundId.Ambient);
		AudioManager.PlayBgm(SoundId.Bgm);
	}
}