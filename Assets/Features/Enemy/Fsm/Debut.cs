using UnityEngine;

namespace Entity.Fsm {
	public class Debut: IState {
		private float _time;
		public void Init(EnemyBase pTarget) {}
		public void Update(EnemyBase pTarget) {
			var d = Time.time - _time;
			if (d >= pTarget.Setting.ReactionDuration) {
				pTarget.ChangeState(State.Patrol);
				return;
			}
				
			var t = pTarget.Setting.ReactionHeadGraph.Evaluate(d / pTarget.Setting.ReactionDuration);
			
		}
		public void Enter(EnemyBase pTarget, State pPrev) {
			_time = Time.time;
		}
		public void Exit(EnemyBase pTarget, State pNext) {}
	}
}