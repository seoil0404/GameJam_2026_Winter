using System;
using UnityEngine;

namespace Entity {
	
	[RequireComponent(typeof(MeshRenderer))]
	public class DebutShower: MonoBehaviour {
		private MeshRenderer _renderer;
		[SerializeField]private EnemyBase _enemy;

		private void Awake() {
			_renderer = GetComponent<MeshRenderer>();
		}

		private void Update() {
			_renderer.material.SetFloat("_Value", _enemy.Debut);
		}
	}
}