namespace Entity.Fsm {
	public class Idle: IState {
		public void Init(EnemyBase pTarget) { }
		public void Update(EnemyBase pTarget) { }
		public void Enter(EnemyBase pTarget, State pPrev) { }
		public void Exit(EnemyBase pTarget, State pNext) {}
	}
}