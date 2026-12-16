using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class SingleSidedPlanarMirror : PlanarMirrorRenderer {
	[SerializeField] private MeshRenderer frontFace;

	protected override MeshRenderer SelectFace(bool front) => front ? frontFace : null;
	protected override bool UseReflectionMipmaps => true;
}
