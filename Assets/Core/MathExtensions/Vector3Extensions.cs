using UnityEngine;

public static class Vector3Extensions {

	public static Vector2 ToVector2WithoutX(this Vector3 vector3) => new(vector3.y, vector3.z);
	public static Vector2 ToVector2WithoutY(this Vector3 vector3) => new(vector3.x, vector3.z);
	public static Vector2 ToVector2WithoutZ(this Vector3 vector3) => new(vector3.x, vector3.y);

}