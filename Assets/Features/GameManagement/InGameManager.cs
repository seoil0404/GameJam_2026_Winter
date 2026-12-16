using System;
using Extension;

public class InGameManager : MonoSingleton<InGameManager> {
	protected override bool IsNarrowSingleton => true;
	public Player Player { get; set; }
	public void GameOver(){}

	private void Start() {
		AudioManager.PlayBgm(SoundId.Ambient);
		AudioManager.PlayBgm(SoundId.Bgm);
	}
}