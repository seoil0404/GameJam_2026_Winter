using Extension;

public class InGameManager : MonoSingleton<InGameManager> {
	public Player Player { get; set; }
	public void GameOver(){}
}