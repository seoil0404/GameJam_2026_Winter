using UnityEngine;

public class LaserEdge : MonoBehaviour {

	SoundHandle _soundHandle;

	private void Start() {
		_soundHandle = AudioManager.PlaySfxAt(SoundId.LaserSoundData, transform.position);
	}

	private void Update() {
		_soundHandle.SetPosition(transform.position);
	}

	private void OnEnable() {
		_soundHandle.Resume();
	}

	private void OnDisable() {
		_soundHandle.Pause();
	}

	private void OnDestroy() {
		_soundHandle.Stop();
	}

}