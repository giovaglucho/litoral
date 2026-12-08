using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;

namespace Litoral.Simulation.Navigation
{
    /// <summary>
    /// Ruta del GPS (mapa grande): el camino más corto por las calles desde donde estás hasta el punto marcado.
    /// Sale del tramo de calle más cercano, sigue las esquinas y llega al tramo más cercano al destino.
    /// </summary>
    public sealed class GpsRoute
    {
        public readonly List<Vec3> Points = new List<Vec3>();
        public Vec3 Target { get; private set; }
        public bool Active => Points.Count > 0;

        /// <summary>Metros que quedan siguiendo la ruta.</summary>
        public float Length
        {
            get
            {
                float total = 0f;
                for (int i = 1; i < Points.Count; i++) total += (Points[i] - Points[i - 1]).HorizontalLength;
                return total;
            }
        }

        public void Clear() => Points.Clear();

        /// <summary>Arma la ruta de <paramref name="from"/> a <paramref name="to"/> por las calles.</summary>
        public void Plan(StreetGraph streets, Vec3 from, Vec3 to)
        {
            Points.Clear();
            Target = to;
            if (streets == null || streets.Count == 0)
            {
                Points.Add(from);
                Points.Add(to);
                return;
            }
            (int a0, int a1, Vec3 onStart) = NearestEdge(streets, from);
            (int b0, int b1, Vec3 onEnd) = NearestEdge(streets, to);

            // Mismo tramo: derecho por la calle.
            if ((a0 == b0 && a1 == b1) || (a0 == b1 && a1 == b0))
            {
                Add(from);
                Add(onStart);
                Add(onEnd);
                Add(to);
                return;
            }

            List<int> best = null;
            float bestCost = float.PositiveInfinity;
            foreach (int start in new[] { a0, a1 })
            {
                foreach (int end in new[] { b0, b1 })
                {
                    List<int> path = streets.Path(start, end);
                    if (path.Count == 0) continue;
                    float cost = (streets.Nodes[start] - onStart).HorizontalLength + streets.Length(path)
                        + (streets.Nodes[end] - onEnd).HorizontalLength;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = path;
                    }
                }
            }
            Add(from);
            Add(onStart);
            if (best != null)
            {
                foreach (int node in best) Add(streets.Nodes[node]);
            }
            Add(onEnd);
            Add(to);
        }

        /// <summary>
        /// Avanza la ruta con la posición del jugador: saca lo ya recorrido. Devuelve false si se desvió más de
        /// <paramref name="offRoute"/> metros (hay que recalcular).
        /// </summary>
        public bool Follow(Vec3 position, float offRoute)
        {
            if (Points.Count < 2) return true;
            int bestSegment = 0;
            float bestDistance = float.PositiveInfinity;
            Vec3 bestPoint = Points[0];
            // Solo los primeros tramos: no se "salta" a una parte de la ruta que pasa cerca más adelante.
            int last = Math.Min(Points.Count - 1, 4);
            for (int i = 0; i < last; i++)
            {
                Vec3 p = Closest(Points[i], Points[i + 1], position);
                float d = (p - position).HorizontalLength;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    bestSegment = i;
                    bestPoint = p;
                }
            }
            if (bestDistance > offRoute) return false;
            Points.RemoveRange(0, bestSegment + 1);
            Points.Insert(0, position);
            if (Points.Count > 1 && (Points[1] - bestPoint).HorizontalLength > 0.01f) Points.Insert(1, bestPoint);
            return true;
        }

        /// <summary>Llegó: está a menos de <paramref name="radius"/> metros del destino.</summary>
        public bool Arrived(Vec3 position, float radius) => Active && (Target - position).HorizontalLength <= radius;

        /// <summary>El tramo de calle más cercano (sus dos esquinas) y el punto de ese tramo más cerca de <paramref name="point"/>.</summary>
        public static (int a, int b, Vec3 point) NearestEdge(StreetGraph streets, Vec3 point)
        {
            int bestA = 0, bestB = 0;
            Vec3 bestPoint = streets.Nodes[0];
            float best = float.PositiveInfinity;
            for (int a = 0; a < streets.Count; a++)
            {
                foreach (int b in streets.Neighbors(a))
                {
                    if (b < a) continue;
                    Vec3 p = Closest(streets.Nodes[a], streets.Nodes[b], point);
                    float d = (p - point).HorizontalLength;
                    if (d < best)
                    {
                        best = d;
                        bestA = a;
                        bestB = b;
                        bestPoint = p;
                    }
                }
            }
            return (bestA, bestB, bestPoint);
        }

        private void Add(Vec3 p)
        {
            if (Points.Count > 0 && (Points[Points.Count - 1] - p).HorizontalLength < 0.5f) return;
            Points.Add(p);
        }

        private static Vec3 Closest(Vec3 a, Vec3 b, Vec3 p)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z;
            float lengthSquared = dx * dx + dz * dz;
            if (lengthSquared < 1e-6f) return a;
            float t = ((p.X - a.X) * dx + (p.Z - a.Z) * dz) / lengthSquared;
            t = Math.Clamp(t, 0f, 1f);
            return new Vec3(a.X + dx * t, a.Y + (b.Y - a.Y) * t, a.Z + dz * t);
        }
    }
}
