using UnityEngine;

public static class Vector2Extensions {
	public static Vector2 ComplexMultiple(this Vector2 lhs, Vector2 rhs) =>
		new Vector2(lhs.x * rhs.x - lhs.y * rhs.y, lhs.x * rhs.y + lhs.y * rhs.x);

	public static Vector3 ToVector3WithZ(this Vector2 lhs, float pValue = 0) =>
		new(lhs.x, lhs.y, pValue);
	public static Vector3 ToVector3WithY(this Vector2 lhs, float pValue = 0) =>
		new(lhs.x, pValue, lhs.y);
	public static Vector3 ToVector3WIthX(this Vector2 lhs, float pValue = 0) =>
		new(pValue, lhs.x, lhs.y);

	public static Vector2 FlipX(this Vector2 lhs) => new(-lhs.x, lhs.y);
	public static Vector2 FlipY(this Vector2 lhs) => new(lhs.x, -lhs.y);
	public static Vector2 DirectionVector(this float pTheta) => new(Mathf.Cos(pTheta), Mathf.Sin(pTheta));
}