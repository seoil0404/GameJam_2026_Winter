using UnityEngine;
using UnityEngine.AI;

namespace Entity.Fsm {
	public class Patrol: IState {
		private const float _trashHold = 0.1f;  
		private bool _increase = true;
		private int _idx = 0;
		private Vector3 _lastPos;

		//==================================================|| Methods	
		public void Init(EnemyBase pTarget) { }
		public void Update(EnemyBase pTarget) {
			var agent = pTarget.Agent;
			if (agent.remainingDistance > _trashHold) {
				switch (pTarget.Points[_idx].Type) {
					case PointType.Stay:
						pTarget.ChangeState(State.Check);		
						break;
				}
				return;
			}

			var delta = _increase ? 1 : -1;
			_idx += delta;

			if (_idx < 0 || _idx >= pTarget.Points.Count) {
				_idx -= 2 * delta;
				_increase = !_increase;
			}

			agent.SetDestination(pTarget.Points[_idx].transform.position);
		}

		public void Enter(EnemyBase pTarget, State pPrev) {}

		public void Exit(EnemyBase pTarget, State pNext) {
			_lastPos = pTarget.transform.position;
		}
	}
}