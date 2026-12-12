using FotF.Logic;
using UnityEngine;

namespace FotF.View
{
    /// <summary>Vec2 (Logic) ↔ Vector2 (Unity).</summary>
    public static class VecExt
    {
        public static Vec2 ToVec(this Vector2 v) => new Vec2(v.x, v.y);
        public static Vec2 ToVec(this Vector3 v) => new Vec2(v.x, v.y);
        public static Vector2 ToVector(this Vec2 v) => new Vector2(v.X, v.Y);
        public static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
        public static float Deg(this Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
    }
}
