using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

public class DyingEffect : MonoBehaviour {

	//======================================================================| Fields

	private ParticleSystem[] _particles;
	private VisualEffect[] _effects;

	//======================================================================| Unity Methods

	private void Awake() {
		_particles = GetComponentsInChildren<ParticleSystem>().ToArray();
		_effects = GetComponentsInChildren<VisualEffect>().ToArray();
		AudioManager.PlaySfxAt(SoundId.DyingSound, transform.position);
	}

	private void Update() {
		
		foreach (var particle in _particles) {
			if (particle.IsAlive(true)) return;
		}

		foreach (var effects in _effects) {
			if (effects.aliveParticleCount > 0) return;
		}

		Destroy(this);	

	}

}