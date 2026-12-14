using UnityEngine;

namespace Entity.Fsm {
	public class Check: IState {
		private float _in;
		private const float _duration = 2;
		
		public void Init(EnemyBase pTarget) { }
		public void Update(EnemyBase pTarget) {
			if (Time.time - _in <= _duration) {
				pTarget.ChangeState(State.Patrol);
				return;
			}
		}
		public void Enter(EnemyBase pTarget, State pPrev) {
			_in = Time.time;
		}
		public void Exit(EnemyBase pTarget, State pNext) { }
	}
}