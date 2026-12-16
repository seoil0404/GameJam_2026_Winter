

using System.Linq;
using Extension;
using UnityEngine;

namespace Features.Mirror {
    [DefaultExecutionOrder(10000)]
    public class MirrorManager : MonoBehaviour {
        [SerializeField] private Mirror[] _mirrors;

        private void LateUpdate() {
            var source = Camera.main;

            if (source == null)
                return;

            var view = source.transform.rotation * Vector3.forward;
            // 1. 모든 거울 카메라의 위치 및 회전 갱신
            foreach (var mirror in _mirrors) {
                if (mirror == null)
                    continue;

                var temp = source;
                if (view.Dot(mirror.Normal) > 0.1f) {
                    var candis = _mirrors.Where(m => m.Normal.Dot(mirror.Normal) < -0.5f);
                    var min = float.MaxValue;
                    foreach (var m in candis) {
                        var t = (m.transform.position - mirror.transform.position).sqrMagnitude;
                        if (min > t) {
                            min = t;
                            temp = m.VC;
                        }

                    }
                }
                mirror.Prepare(temp);
            }

            // 2. 모든 거울 카메라 렌더링
            // 이 시점에는 모든 Material이 이전 프레임 텍스처를 사용
            foreach (var mirror in _mirrors) {
                if (mirror == null)
                    continue;

                mirror.Render();
            }

            // 3. 모든 렌더링 완료 후 한꺼번에 텍스처 교체
            foreach (var mirror in _mirrors) {
                if (mirror == null)
                    continue;

                mirror.SwapBuffers();
            }
        }
    }
}
