using System.Collections.Generic;
using Entity.Fsm;
using UnityEngine;
using UnityEngine.AI;

namespace Entity {
	[RequireComponent(typeof(NavMeshAgent))]
	public class EnemyBase : MonoBehaviour {

		//==================================================|| Properties	
		public IReadOnlyList<Point> Points => _points;
		public NavMeshAgent Agent { get; private set; }
		public State State { get; private set; } = State.Patrol;
		
		protected IState _stateModule => _stateMatch[State];
		
		//==================================================|| Fields	
		[SerializeField] private List<Point> _points;
		[SerializeField] private float _speed;
		
		protected virtual IReadOnlyDictionary<State, IState> _stateMatch { get; } = new Dictionary<State, IState>() {
			{ State.Patrol, new Patrol()},
			{ State.Check, new Check()},
		};

		//==================================================|| Methods	
		public void ChangeState(State pState) {
			if (State == pState) return;
			if (!_stateMatch.TryGetValue(pState, out var module))
				return;

			_stateModule.Exit(this, pState);
			var prev = State;
			State = pState;
			module.Enter(this, prev);
		}
		
		//==================================================|| Unity Logics	
		private void Start() {
			Agent = GetComponent<NavMeshAgent>();
		}

		private void Update() {
			_stateModule.Update(this);
		}
	}
}