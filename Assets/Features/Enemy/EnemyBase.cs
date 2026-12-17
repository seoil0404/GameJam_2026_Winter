using System;
using System.Collections.Generic;
using Entity.Fsm;
using Extension;
using Extension.Test;
using Features.Dying;
using UnityEngine;
using UnityEngine.AI;

namespace Entity {
	[RequireComponent(typeof(NavMeshAgent))]
	[RequireComponent(typeof(EntityAnimatorController))]
	public class EnemyBase : DyableBase {

		//==================================================|| Properties	

		private static event Action<Vector3> _onDeath;
		public IReadOnlyList<Point> Points => _points;
		public NavMeshAgent Agent { get; private set; }
		public float Debut { get; private set; }
		[field: SerializeField] public State State { get; private set; } = State.Patrol;
		public Vector3 DebutPoint { get; private set; }
		public EntityAnimatorController Animator { get; private set; }
		[field: SerializeField] public EnemySetting Setting { get; private set; }
		[field: SerializeField] public Transform Head { get; private set; }
		[field: SerializeField] public bool CycleMove { get; private set; }
		[field: SerializeField] public float DefaultSpeed { get; private set; } = 1.5f;
		
		protected IState _stateModule => _stateMatch[State];
		
		//==================================================|| Fields	
		[SerializeField] private bool _lockStateChange = false; 
		[SerializeField] private List<Point> _points;
		[SerializeField] private bool _hasReaction;
		[SerializeField] private DyingEffect _dyingEffect;
		[SerializeField] private DebutShower _debutShower;
		[SerializeField] private Find _findEffect;
		private float _debutStamp; 
		private float _prevDebut; 
		private Vector3 _prevPos; 
		
		protected virtual IReadOnlyDictionary<State, IState> _stateMatch { get; } = new Dictionary<State, IState>() {
			{ State.Patrol, new Patrol()},
			{ State.Check, new Check()},
			{ State.Reaction, new Check()},
			{ State.Idle, new Idle()},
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

		public static void Init() {
			_onDeath = null;
		}
		
		public void ChangeState(State pState) {
			if (_lockStateChange) return;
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
			var view = Head.transform.rotation * Vector3.forward;
			var diff = player.transform.position - transform.position;
			if (diff.y < -Player.Height || diff.y >= Setting.ViewHeight) return 0;
			
			var mag = diff.ToVector2WithoutY().magnitude;
			if (mag > Setting.ViewRange) return 0;
			
			var angle = Math.Abs(
					Vector2.SignedAngle(view.ToVector2WithoutY(), diff.ToVector2WithoutY())
				) / Setting.ViewAngle;
			
			if (angle > 1.5f) return 0;
			if (!Physics.Raycast(transform.position, diff, out var hit))
				return 0;
			if (hit.collider.gameObject != player.gameObject)
				return 0;

			if (mag <= Setting.OutRange)
				return -1;
			var v = 0.55f;
			if (angle <= 0.5f)
				v *= 1.3f;
			if (player.IsCrouching)
				v *= 0.75f;
			return v;
		}

		private void DebutUpdate() {
			var delta = DebutDelta();
			if (delta <= -1f) {
				SusPlayer();
				return;
			}
			if (delta == 0) {
				if (_prevDebut != 0) {
					_debutStamp = Time.time;
				}

				if (Time.time - _debutStamp > Setting.DebutDescreaseDelay) {
					Debut = Math.Max(0, Debut - Time.deltaTime * Setting.DebutDescreaseSpeed);
				}
			}

			_prevDebut = delta;
			Debut = Math.Min(1.1f, Debut + Time.deltaTime * delta);
			if(Debut >= 1 && (
				!InGameManager.Instance.Player.IsDead ||
				!InGameManager.Instance.Player.IsSused
			)) SusPlayer();
		}

		private bool _isSused = false;
		private void SusPlayer() {

			if (_isSused) return;
			_isSused = true;

			_debutShower.gameObject.SetActive(false);
			_findEffect.gameObject.SetActive(true);
			_findEffect.Animation();
			
			Agent.enabled = false;
			GetComponent<Rigidbody>().isKinematic = true;

			var player = InGameManager.Instance.Player;
			var direction = player.transform.position - transform.position;
			direction.y = 0f;

			if (direction.sqrMagnitude > 0.0001f) {
				transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
			}

			GetComponentInChildren<EnemyCameraFollower>().IsEnabled = true;
			Animator.Surprise();

			InGameManager.Instance.OnDetected();

		}
		
		private void DebutRegister(Vector3 pPos) {
			if (!_hasReaction) return;
			DebutPoint = pPos;
			ChangeState(State.Reaction);
		}

		private void Death() {
			_onDeath -= DeathMessage;
			_onDeath?.Invoke(transform.position);
			Destroy(gameObject);
		}
		
		private void DeathMessage(Vector3 pPos) {
			if ((pPos - transform.position).ToVec2().sqrMagnitude > Setting.DebutReactionRange * Setting.DebutReactionRange) 
				return;
			DebutRegister(pPos);
		}
		//==================================================|| Unity Logics	
		private void Start() {
			_onDeath += DeathMessage;

			Animator = GetComponent<EntityAnimatorController>();
			Animator.InitializeSpeeds(1f, 1.6F, 10f);
			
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

		private void FixedUpdate() {
			
			var position = transform.position;

			var physicalVelocity = Agent.velocity;//.ToVector2WithoutY();
				//(position - _prevPos) / Time.fixedDeltaTime;

			_prevPos = position;

			var localVelocity = transform.InverseTransformDirection(
				physicalVelocity
			);

			Animator.HorizontalVelocity = new Vector2(
				localVelocity.x,
				localVelocity.z
			);
			
		}

#if UNITY_EDITOR
		private void OnDrawGizmos() {

			if (Setting == null) return;
			var middle = Head.transform.forward.ToVector2WithoutY();
			var outer = new Vector2(
				Mathf.Cos(1.5f * Setting.ViewAngle * Mathf.Deg2Rad),
				Mathf.Sin(1.5f * Setting.ViewAngle * Mathf.Deg2Rad)
			);
			var inner = new Vector2(
				Mathf.Cos(0.5f * Setting.ViewAngle * Mathf.Deg2Rad),
				Mathf.Sin(0.5f * Setting.ViewAngle * Mathf.Deg2Rad)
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
			
			
			Draw(Vector3.up * Setting.ViewHeight);
			Draw(Setting.ViewRange * left);
			Draw(Setting.ViewRange * right);
			Draw(Setting.ViewRange * left2);
			Draw(Setting.ViewRange * right2);
			Circle(transform.position, Setting.OutRange);
				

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

		[TestMethod(pRuntimeOnly: true)]
		public override void Kill() {
			Instantiate(_dyingEffect, transform.position, Quaternion.identity);
			Death();
		}
	}
}