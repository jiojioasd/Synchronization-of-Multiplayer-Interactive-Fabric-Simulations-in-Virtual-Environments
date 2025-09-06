using UnityEngine;

public class Quaternions
{
    public static float Distance(Quaternion s, Quaternion r)
    {
        return 2 * Mathf.Acos(Mathf.Abs((Quaternion.Inverse(s) * r).w));
    }



}

public static class QuaternionExtensions
{
    public static Quaternion Multiply(this Quaternion q, float v)
    {
        return new Quaternion(
            q.x * v,
            q.y * v,
            q.z * v,
            q.w * v
            );
    }

    public static Quaternion Negate(this Quaternion q)
    {
        return Multiply(q, -1f);
    }

    public static Quaternion Add(this Quaternion q, Quaternion r)
    {
        return new Quaternion(
            q.x + r.x,
            q.y + r.y,
            q.z + r.z,
            q.w + r.w
            );
    }
}

