using System.Collections.Generic;
using Entity.Fsm;
using Extension;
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
		
		protected virtual IReadOnlyDictionary<State, IState> _stateMatch { get; } = new Dictionary<State, IState>() {
			{ State.Patrol, new Patrol()},
			{ State.Check, new Check()},
		};

		//==================================================|| Methods	
		public void ChangeState(State pState) {
			if (State == pState) return;
			if (!_stateMatch.TryGetValue(pState, out var module))
				return;

			Debug.Log($"End {State}");
			_stateModule.Exit(this, pState);
			var prev = State;
			State = pState;
			Debug.Log($"Enter {State}");
			module.Enter(this, prev);
		}

		private void Check() {
			var view = (transform.rotation * Vector3.forward).ToVec2();
			var position = transform.position; //player pos
			var diff = transform.position - position;
			var mag = position.x * Vector2.Angle(view, diff);
		}
		
		//==================================================|| Unity Logics	
		private void Start() {
			Agent = GetComponent<NavMeshAgent>();
			foreach (var (_, state) in _stateMatch) {
				state.Init(this);
			}
		}

		private void Update() {
			Debug.Log(Agent.speed);
			_stateModule.Update(this);
		}
	}
}