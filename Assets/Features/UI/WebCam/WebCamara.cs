using UnityEngine;
using UnityEngine.UI;

namespace Features.UI.WebCam {
	public class WebCamara: MonoBehaviour {
		[SerializeField] private RawImage _image;
		
		private void Awake() {
			if (WebCamTexture.devices.Length <= 0) {
				Debug.Log("This computer didn't have camera");
				return;
			}
			var device = WebCamTexture.devices[0];
			var texture = new WebCamTexture(device.name);
			texture.Play();
			_image.texture = texture;
		}
	}
}