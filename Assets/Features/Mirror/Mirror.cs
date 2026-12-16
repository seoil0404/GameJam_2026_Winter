using Extension;
using UnityEngine;

namespace Features.Mirror {
	[RequireComponent(typeof(MeshRenderer))]
	public class Mirror : MonoBehaviour {
		[SerializeField] private int _detail = 512;
		[field: SerializeField] public Camera VC { get; private set; }
		[SerializeField] private float _clipOffset = 0.02f;
		[SerializeField] private string _textureProperty = "_MainTex";
		public Vector3 Normal => transform.rotation * Vector3.up;

		private MeshRenderer _renderer;
		private MaterialPropertyBlock _propertyBlock;

		private RenderTexture _readTexture;
		private RenderTexture _writeTexture;

		public RenderTexture WriteTexture => _writeTexture;

		private void Awake() {
			_renderer = GetComponent<MeshRenderer>();
			_propertyBlock = new MaterialPropertyBlock();

			CreateTextures();

			if (VC != null) {
				VC.enabled = false;
				VC.aspect = (float)_detail / _detail;
			}

			ApplyTexture();
		}

		private void CreateTextures() {
			_readTexture = CreateRenderTexture("Mirror_Read");
			_writeTexture = CreateRenderTexture("Mirror_Write");
		}

		private RenderTexture CreateRenderTexture(string textureName) {
			var texture = new RenderTexture(
				_detail,
				_detail,
				24,
				RenderTextureFormat.ARGB32
			);

			texture.name = textureName;
			texture.filterMode = FilterMode.Bilinear;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.Create();

			return texture;
		}

		// 카메라 위치 및 회전 갱신
		public void Prepare(Camera source) {
			if (source == null || VC == null)
				return;

			var normal = transform.up.normalized;
			var center = transform.position;

			var relativePosition =
				source.transform.position - center;

			var reflectedPosition =
				Vector3.Reflect(relativePosition, normal);

			VC.transform.position =
				center + reflectedPosition;

			var reflectedForward = Vector3.Reflect(
				source.transform.forward, normal
			);

			var reflectedUp = Vector3.Reflect(
				source.transform.up, normal
			);


			VC.transform.rotation =
				Quaternion.LookRotation(
					reflectedForward,
					reflectedUp
				);

			ApplyOblique(center, normal, source.transform.position);
		}

		private void ApplyOblique(
			Vector3 planePosition,
			Vector3 planeNormal,
			Vector3 sourcePosition
		) {
			if (Vector3.Dot(
					sourcePosition - planePosition,
					planeNormal
				) < 0f) {
				planeNormal = -planeNormal;
			}

			var clipPosition =
				planePosition + planeNormal * _clipOffset;

			var worldToCamera = VC.worldToCameraMatrix;

			var cameraPosition =
				worldToCamera.MultiplyPoint(clipPosition);

			var cameraNormal =
				worldToCamera.MultiplyVector(planeNormal).normalized;

			var clipPlane = new Vector4(
				cameraNormal.x,
				cameraNormal.y,
				cameraNormal.z,
				-Vector3.Dot(cameraPosition, cameraNormal)
			);

			VC.ResetProjectionMatrix();

			VC.projectionMatrix =
				VC.CalculateObliqueMatrix(clipPlane);
		}

		// 이번 프레임의 출력은 WriteTexture에 저장
		public void Render() {
			if (VC == null || _writeTexture == null)
				return;

			VC.targetTexture = _writeTexture;
			VC.Render();
		}

		// 모든 카메라 렌더링이 끝난 후 호출
		public void SwapBuffers() {
			var temp = _readTexture;

			_readTexture = _writeTexture;
			_writeTexture = temp;

			ApplyTexture();
		}

		private void ApplyTexture() {
			if (_renderer == null || _readTexture == null)
				return;

			_renderer.GetPropertyBlock(_propertyBlock);

			_propertyBlock.SetTexture(
				_textureProperty,
				_readTexture
			);

			_renderer.SetPropertyBlock(_propertyBlock);
		}

		private void OnDestroy() {
			ReleaseTexture(_readTexture);
			ReleaseTexture(_writeTexture);
		}

		private void ReleaseTexture(RenderTexture texture) {
			if (texture == null)
				return;

			texture.Release();
			Destroy(texture);
		}
	}
}