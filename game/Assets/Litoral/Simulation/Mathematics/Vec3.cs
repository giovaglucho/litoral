using System;

namespace Litoral.Simulation.Mathematics
{
    /// <summary>
    /// Vector 3D propio de la simulación (no depende de UnityEngine).
    /// Ejes como en Unity: X a la derecha, Y arriba, Z adelante.
    /// </summary>
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>Largo en el plano horizontal (ignora Y).</summary>
        public float HorizontalLength => MathF.Sqrt(X * X + Z * Z);

        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);

        public Vec3 WithY(float y) => new Vec3(X, y, Z);

        public Vec3 Horizontal => new Vec3(X, 0f, Z);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public static Vec3 operator *(float s, Vec3 a) => a * s;

        /// <summary>
        /// Mueve <paramref name="current"/> hacia <paramref name="target"/> sin pasarse de <paramref name="maxDelta"/>.
        /// </summary>
        public static Vec3 MoveTowards(Vec3 current, Vec3 target, float maxDelta)
        {
            Vec3 delta = target - current;
            float distance = delta.Length;
            if (distance <= maxDelta || distance < 1e-6f) return target;
            return current + delta * (maxDelta / distance);
        }

        public bool Equals(Vec3 other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object obj) => obj is Vec3 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }
}
