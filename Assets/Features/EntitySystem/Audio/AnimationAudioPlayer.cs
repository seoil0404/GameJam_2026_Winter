using System;
using System.Collections.Generic;
using UnityEngine;

namespace Features.EntitySystem.Audio {
	public class AnimationAudioPlayer: MonoBehaviour {
		[SerializeField] private Animator _anim;
		private bool _last = false;
		
		public void Walk() =>
				AudioManager.PlaySfxAt(SoundId.Walk, transform.position);
		public void Run() =>
			AudioManager.PlaySfxAt(SoundId.Run, transform.position);
		public void Crouching() =>
			AudioManager.PlaySfxAt(SoundId.Crouching, transform.position);
		public void Landing() =>
			AudioManager.PlaySfxAt(SoundId.Landing, transform.position);
	}
}