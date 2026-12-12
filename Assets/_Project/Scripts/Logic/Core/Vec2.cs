using System;

namespace FotF.Logic
{
    /// <summary>2D-вектор для Logic (без UnityEngine). View переводит в Vector2 и обратно.</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X, Y;
        public Vec2(float x, float y) { X = x; Y = y; }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);
        public static readonly Vec2 Right = new Vec2(1f, 0f);
        public static readonly Vec2 Up = new Vec2(0f, 1f);

        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public float SqrLength => X * X + Y * Y;
        public Vec2 Normalized { get { float l = Length; return l > 1e-6f ? new Vec2(X / l, Y / l) : Zero; } }
        /// <summary>Угол в градусах: 0 — вправо, 90 — вверх.</summary>
        public float AngleDeg => (float)(Math.Atan2(Y, X) * 180.0 / Math.PI);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);
        public static Vec2 operator *(float k, Vec2 a) => new Vec2(a.X * k, a.Y * k);
        public static Vec2 operator /(Vec2 a, float k) => new Vec2(a.X / k, a.Y / k);

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public static Vec2 FromAngle(float degrees)
        {
            double r = degrees * Math.PI / 180.0;
            return new Vec2((float)Math.Cos(r), (float)Math.Sin(r));
        }
        public Vec2 Rotate(float degrees)
        {
            double r = degrees * Math.PI / 180.0; float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new Vec2(X * c - Y * s, X * s + Y * c);
        }
        /// <summary>Перпендикуляр (поворот на +90°).</summary>
        public Vec2 Perp => new Vec2(-Y, X);
        /// <summary>Отражение от поверхности с нормалью n (n — единичный).</summary>
        public Vec2 Reflect(Vec2 n) { float d = Dot(this, n); return new Vec2(X - 2f * d * n.X, Y - 2f * d * n.Y); }

        /// <summary>Знаковый угол от a к b, градусы (−180..180].</summary>
        public static float SignedAngle(Vec2 a, Vec2 b)
        {
            float d = b.AngleDeg - a.AngleDeg;
            while (d > 180f) d -= 360f;
            while (d <= -180f) d += 360f;
            return d;
        }

        public bool Equals(Vec2 o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
