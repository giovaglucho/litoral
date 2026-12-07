using System;

namespace Litoral.Simulation.Mathematics
{
    /// <summary>Utilidades de ángulos en grados (rumbo: 0 = +Z, 90 = +X).</summary>
    public static class Angles
    {
        /// <summary>Lleva el ángulo al rango (-180, 180].</summary>
        public static float Normalize(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees <= -180f) degrees += 360f;
            return degrees;
        }

        /// <summary>Diferencia más corta de <paramref name="from"/> a <paramref name="to"/>.</summary>
        public static float Delta(float from, float to) => Normalize(to - from);

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float delta = Delta(current, target);
            if (MathF.Abs(delta) <= maxDelta) return Normalize(target);
            return Normalize(current + MathF.Sign(delta) * maxDelta);
        }

        /// <summary>Rumbo (en grados) de una dirección horizontal.</summary>
        public static float HeadingOf(float x, float z) => MathF.Atan2(x, z) * (180f / MathF.PI);

        /// <summary>Gira un vector local (derecha, adelante) según un rumbo y lo devuelve en el mundo.</summary>
        public static Vec3 RotateByHeading(float right, float forward, float headingDegrees)
        {
            float radians = headingDegrees * (MathF.PI / 180f);
            float sin = MathF.Sin(radians);
            float cos = MathF.Cos(radians);
            return new Vec3(right * cos + forward * sin, 0f, -right * sin + forward * cos);
        }
    }
}
