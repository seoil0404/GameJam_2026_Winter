using System;
using UnityEngine;
using UnityEngine.AI;

namespace Entity.Fsm {
	public class Patrol: IState {
		private const float _trashHold = 0.2f;
		private const float _speed = 1.5f;  
		private bool _increase = true;
		private int _idx = -1;
		private Vector3? _lastPos;

		//==================================================|| Methods	
		public void Init(EnemyBase pTarget) {
			pTarget.Agent.SetDestination(pTarget.Points[0].transform.position);
		}
		
		public void Update(EnemyBase pTarget) {
			var agent = pTarget.Agent;
			if (agent.remainingDistance >= _trashHold) {
				/*
				if (agent.velocity.magnitude < 0.01f) {
					SetNext(pTarget);
				}
				*/
				return;
			}
			
			switch (pTarget.Points[_idx].Type) {
				case PointType.Stay:
					agent.ResetPath();
					pTarget.ChangeState(State.Check);		
					break;
				case PointType.Way:
					SetNext(pTarget);
					break;
			}
		}

		/*public void Set(int pIdx, Point pPoint) {
			_idx = pIdx;
			_lastPos = pPoint.transform.position;
		}*/
		
		public void Enter(EnemyBase pTarget, State pPrev) {
			SetNext(pTarget);
			pTarget.Agent.speed = _speed;
		}

		public void Exit(EnemyBase pTarget, State pNext) {
			_lastPos = pTarget.transform.position;
		}

		private void SetNext(EnemyBase pTarget) {
			if (_lastPos.HasValue) {
				if ((_lastPos.Value - pTarget.transform.position).magnitude > _trashHold) {
					pTarget.Agent.SetDestination(_lastPos.Value);		
					_lastPos = null;
					return;	
				}
				
				_lastPos = null;
			}
			
			var delta = _increase ? 1 : -1;
			_idx += delta;

			if (_idx < 0 || _idx >= pTarget.Points.Count) {
				if (pTarget.CycleMove) {
					_idx = 0;
				}
				else {
					_idx -= 2 * delta;
					_increase = !_increase;	
				}
			}
			pTarget.Agent.SetDestination(pTarget.Points[_idx].transform.position);		
		} 
	}
}