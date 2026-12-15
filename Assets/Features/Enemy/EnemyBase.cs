using System;
using System.Collections.Generic;
using Entity.Fsm;
using Extension;
using Extension.Test;
using UnityEngine;
using UnityEngine.AI;

namespace Entity {
	[RequireComponent(typeof(NavMeshAgent))]
	public class EnemyBase : MonoBehaviour {

		//==================================================|| Properties	

		private static event Action<Vector3> _onDeath;
		public IReadOnlyList<Point> Points => _points;
		public NavMeshAgent Agent { get; private set; }
		public float Debut { get; private set; }
		public State State { get; private set; } = State.Patrol;
		public Vector3 DebutPoint { get; private set; }
		
		protected IState _stateModule => _stateMatch[State];
		
		//==================================================|| Fields	
		[SerializeField] private List<Point> _points;
		[SerializeField] private bool _hasReaction;
		[SerializeField] private EnemySetting _setting;
		private float _debutStamp; 
		private float _prevDebut; 
		
		protected virtual IReadOnlyDictionary<State, IState> _stateMatch { get; } = new Dictionary<State, IState>() {
			{ State.Patrol, new Patrol()},
			{ State.Check, new Check()},
			{ State.Reaction, new Check()},
		};

		//==================================================|| Methods	
		/*public void FindNearestPoint() {
			var idx = 0;
			Point point = null;
			var min = float.MaxValue;
			for (int i = 0; i < _points.Count; i++) {
				var dist = (_points[i].transform.position - transform.position).magnitude;
				if (point == null || dist < min) {
					point = _points[i];
					min = dist;
					idx = i;
				}
			}
			_stateMatch[State.Patrol] as Patrol
		}*/
		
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

		/// <summary>
		/// return debut multiplier
		/// </summary>
		/// <returns>-1 means game over</returns>
		private float DebutDelta() {
			var player = InGameManager.Instance.Player; 
			var view = transform.rotation * Vector3.forward;
			var diff = player.transform.position - transform.position;
			if (diff.y < -Player.Height || diff.y >= _setting.ViewHeight) return 0;
			
			var mag = diff.ToVec2().magnitude;
			if (mag > _setting.ViewRange) return 0;
			
			var angle = Math.Abs(Vector2.SignedAngle(view.ToVector2WithoutY(), diff.ToVector2WithoutY())) / _setting.ViewAngle;
			
			if (angle > 1.5f) return 0;
			if (!Physics.Raycast(transform.position, diff, out var hit))
				return 0;
			if (hit.collider.gameObject != player.gameObject)
				return 0;

			if (mag <= _setting.OutRange)
				return -1;
			var v = 0.25f;
			if (angle <= 0.5f)
				v *= 1.3f;
			if (player.IsCrouching)
				v *= 0.75f;
			return v;
		}

		private void DebutUpdate() {
			var delta = DebutDelta();
			if (delta <= -1f) {
				InGameManager.Instance.GameOver();
				return;
			}
			if (delta == 0) {
				if (_prevDebut != 0) {
					_debutStamp = Time.time;
				}

				if (Time.time - _debutStamp > _setting.DebutDescreaseDelay) {
					Debut = Math.Max(0, Debut - Time.deltaTime * _setting.DebutDescreaseSpeed);
				}
			}

			_prevDebut = delta;
			Debut = Math.Min(1, Debut + Time.deltaTime * delta);
		}

		private void DebutRegister(Vector3 pPos) {
			if (!_hasReaction) return;
			DebutPoint = pPos;
			ChangeState(State.Reaction);
		}

		[TestMethod(pRuntimeOnly: true)]
		public void Death() {
			_onDeath -= DeathMessage;
			_onDeath?.Invoke(transform.position);
			Destroy(gameObject);
		}
		
		private void DeathMessage(Vector3 pPos) {
			if ((pPos - transform.position).ToVec2().sqrMagnitude > _setting.DebutReactionRange * _setting.DebutReactionRange) 
				return;
			DebutRegister(pPos);
		}
		//==================================================|| Unity Logics	
		private void Start() {
			_onDeath += DeathMessage; 
			Agent = GetComponent<NavMeshAgent>();
			Agent.acceleration = 1000000;
			
			foreach (var (_, state) in _stateMatch) {
				state.Init(this);
			}
			_stateModule.Enter(this, default);
		}

		private void Update() {
			_stateModule.Update(this);
			DebutUpdate();
		}

#if UNITY_EDITOR
		private void OnDrawGizmos() {

			if (_setting == null) return;
			var middle = transform.forward.ToVector2WithoutY();
			var outer = new Vector2(
				Mathf.Cos(1.5f * _setting.ViewAngle * Mathf.Deg2Rad),
				Mathf.Sin(1.5f * _setting.ViewAngle * Mathf.Deg2Rad)
			);
			var inner = new Vector2(
				Mathf.Cos(0.5f * _setting.ViewAngle * Mathf.Deg2Rad),
				Mathf.Sin(0.5f * _setting.ViewAngle * Mathf.Deg2Rad)
			);

			var left = middle.ComplexMultiple(outer).ToVector3WithY();
			var right = middle.ComplexMultiple(outer.FlipY()).ToVector3WithY();
			var left2 = middle.ComplexMultiple(inner).ToVector3WithY();
			var right2 = middle.ComplexMultiple(inner.FlipY()).ToVector3WithY();
			
			if (Application.isPlaying && InGameManager.Instance.Player != null) {
				var value = DebutDelta();
				Gizmos.color = value switch {
					-1 => Color.purple,
					< 0.25f => Color.darkGray,
					0.25f => Color.orange,
					> 0.25f => Color.softRed,
				};
			}
			
			
			Draw(Vector3.up * _setting.ViewHeight);
			Draw(_setting.ViewRange * left);
			Draw(_setting.ViewRange * right);
			Draw(_setting.ViewRange * left2);
			Draw(_setting.ViewRange * right2);
			Circle(transform.position, _setting.OutRange);
				

			//'from to' isn't correctly work don't use
			void Circle(Vector3 pCenter, float pRadius, float pTo = 0, float pFrom = 360, float pDetail = 10) {
				var diff = (pFrom - pTo) / (pDetail - 1) * Mathf.Deg2Rad;
				var start = (pTo * Mathf.Deg2Rad).DirectionVector();
				var term = diff.DirectionVector();
				for (int i = 0; i < pDetail; i++) {
					var next = start.ComplexMultiple(term);
					var p1 = pCenter + pRadius * start.ToVector3WithY();
					var p2 = pCenter + pRadius * next.ToVector3WithY();
					Gizmos.DrawLine(p1, p2);				
					start = next;
				}
			}
			
			void Draw(Vector3 pV) {
				Gizmos.DrawRay(transform.position, pV);
			} 
		}
#endif
	}
}