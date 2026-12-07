using System;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.World
{
    /// <summary>
    /// Un Paso: la línea (en el plano horizontal) que separa la Ciudad del Cordón en un cruce.
    /// Cruzarla hacia el lado de afuera es salir de la Ciudad; al revés, entrar.
    /// </summary>
    public sealed class CityPass
    {
        public readonly string Name;
        public readonly Vec3 A;
        public readonly Vec3 B;
        private readonly float outsideSign;

        /// <param name="outsidePoint">Cualquier punto del lado del Cordón.</param>
        public CityPass(string name, Vec3 a, Vec3 b, Vec3 outsidePoint)
        {
            if ((b - a).HorizontalLength < 1e-3f) throw new ArgumentException("La línea del Paso necesita dos puntos distintos");
            Name = name;
            A = a;
            B = b;
            float side = Side(outsidePoint);
            if (MathF.Abs(side) < 1e-6f) throw new ArgumentException("El punto de afuera no puede estar sobre la línea del Paso");
            outsideSign = MathF.Sign(side);
        }

        /// <summary>True si el punto está del lado del Cordón (sin importar si está frente a la línea o no).</summary>
        public bool IsOutside(Vec3 p) => Side(p) * outsideSign > 0f;

        /// <summary>
        /// Cómo cruzó la línea quien se movió de <paramref name="from"/> a <paramref name="to"/>:
        /// +1 salió de la Ciudad, -1 entró, 0 no la cruzó (o pasó por fuera de sus extremos).
        /// </summary>
        public int Crossing(Vec3 from, Vec3 to)
        {
            float s0 = Side(from) * outsideSign;
            float s1 = Side(to) * outsideSign;
            if (s0 <= 0f == s1 <= 0f) return 0;
            // El recorrido tiene que cortar el segmento A-B, no su prolongación.
            float t0 = Cross(to - from, A - from);
            float t1 = Cross(to - from, B - from);
            if (t0 * t1 > 0f) return 0;
            return s1 > 0f ? 1 : -1;
        }

        private float Side(Vec3 p) => Cross(B - A, p - A);

        private static float Cross(Vec3 u, Vec3 v) => u.X * v.Z - u.Z * v.X;
    }
}
