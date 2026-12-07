using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;

namespace Litoral.Simulation.Tests
{
    /// <summary>Vista de prueba: edificios como rectángulos en planta (X, Z) que tapan la línea.</summary>
    public sealed class TestSight : ISightLine
    {
        public readonly List<(float x0, float z0, float x1, float z1)> Blocks = new List<(float, float, float, float)>();

        public bool IsClear(Vec3 from, Vec3 to)
        {
            foreach ((float x0, float z0, float x1, float z1) in Blocks)
            {
                if (Crosses(from, to, x0, z0, x1, z1)) return false;
            }
            return true;
        }

        public bool IsWalkable(Vec3 from, Vec3 to) => IsClear(from, to);

        public bool Inside(Vec3 p)
        {
            foreach ((float x0, float z0, float x1, float z1) in Blocks)
            {
                if (p.X > x0 && p.X < x1 && p.Z > z0 && p.Z < z1) return true;
            }
            return false;
        }

        /// <summary>Si el segmento corta el rectángulo (recorte de Liang–Barsky).</summary>
        private static bool Crosses(Vec3 a, Vec3 b, float x0, float z0, float x1, float z1)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z;
            float t0 = 0f, t1 = 1f;
            float[] p = { -dx, dx, -dz, dz };
            float[] q = { a.X - x0, x1 - a.X, a.Z - z0, z1 - a.Z };
            for (int i = 0; i < 4; i++)
            {
                if (MathF.Abs(p[i]) < 1e-6f)
                {
                    if (q[i] < 0f) return false;
                    continue;
                }
                float t = q[i] / p[i];
                if (p[i] < 0f) t0 = MathF.Max(t0, t);
                else t1 = MathF.Min(t1, t);
                if (t0 > t1) return false;
            }
            return true;
        }
    }
}
