using System;

namespace LastStand.Core.Math
{
    /// <summary>
    /// Engine-free 2D vector (ARCHITECTURE P1). Adapters convert to and from UnityEngine.Vector2.
    /// </summary>
    public readonly struct Float2 : IEquatable<Float2>
    {
        public readonly float X;
        public readonly float Y;

        public Float2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Float2 Zero => new Float2(0f, 0f);
        public static Float2 Right => new Float2(1f, 0f);
        public static Float2 Up => new Float2(0f, 1f);

        public float SqrMagnitude => X * X + Y * Y;
        public float Magnitude => MathF.Sqrt(SqrMagnitude);

        public Float2 Normalized
        {
            get
            {
                float m = Magnitude;
                return m > 1e-6f ? new Float2(X / m, Y / m) : Zero;
            }
        }

        public static Float2 operator +(Float2 a, Float2 b) => new Float2(a.X + b.X, a.Y + b.Y);
        public static Float2 operator -(Float2 a, Float2 b) => new Float2(a.X - b.X, a.Y - b.Y);
        public static Float2 operator -(Float2 a) => new Float2(-a.X, -a.Y);
        public static Float2 operator *(Float2 a, float s) => new Float2(a.X * s, a.Y * s);
        public static Float2 operator *(float s, Float2 a) => new Float2(a.X * s, a.Y * s);
        public static Float2 operator /(Float2 a, float s) => new Float2(a.X / s, a.Y / s);

        public static float Dot(Float2 a, Float2 b) => a.X * b.X + a.Y * b.Y;
        public static float Distance(Float2 a, Float2 b) => (a - b).Magnitude;

        /// <summary>Clamps the vector's length to at most <paramref name="max"/>.</summary>
        public Float2 ClampMagnitude(float max)
        {
            float sqr = SqrMagnitude;
            if (sqr <= max * max) return this;
            float m = MathF.Sqrt(sqr);
            return new Float2(X / m * max, Y / m * max);
        }

        /// <summary>Rotates counter-clockwise by <paramref name="radians"/>.</summary>
        public Float2 Rotate(float radians)
        {
            float c = MathF.Cos(radians);
            float s = MathF.Sin(radians);
            return new Float2(X * c - Y * s, X * s + Y * c);
        }

        /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> by at most <paramref name="maxDelta"/>.</summary>
        public static Float2 MoveTowards(Float2 current, Float2 target, float maxDelta)
        {
            Float2 d = target - current;
            float dist = d.Magnitude;
            if (dist <= maxDelta || dist < 1e-6f) return target;
            return current + d / dist * maxDelta;
        }

        public static Float2 FromAngle(float radians) => new Float2(MathF.Cos(radians), MathF.Sin(radians));

        public bool Equals(Float2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Float2 o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
