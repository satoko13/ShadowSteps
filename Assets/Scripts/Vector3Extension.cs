using UnityEngine;

public static class Vector3Extension
{
    public static Vector3 x0z(this Vector3 v) => new Vector3(v.x, 0, v.z);
    public static Vector2 xz(this Vector3 v) => new Vector2(v.x, v.z);
    public static Vector3 toX0Z(this Vector2 v) => new Vector3(v.x, 0, v.y);
}
