using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// Las calles como un grafo: nodos en las esquinas y tramos que las unen. La policía camina por acá
    /// cuando no ve directo adónde quiere ir.
    /// </summary>
    public sealed class StreetGraph
    {
        public readonly List<Vec3> Nodes = new List<Vec3>();
        private readonly List<List<int>> links = new List<List<int>>();

        public int Count => Nodes.Count;

        public int Add(Vec3 point)
        {
            Nodes.Add(point);
            links.Add(new List<int>());
            return Nodes.Count - 1;
        }

        public void Link(int a, int b)
        {
            if (a == b || links[a].Contains(b)) return;
            links[a].Add(b);
            links[b].Add(a);
        }

        public IReadOnlyList<int> Neighbors(int node) => links[node];

        /// <summary>Cuadrícula de calles: una esquina en cada cruce de las X con las Z, unidas con sus vecinas.</summary>
        public static StreetGraph Grid(IReadOnlyList<float> xs, IReadOnlyList<float> zs, float y)
        {
            var graph = new StreetGraph();
            for (int j = 0; j < zs.Count; j++)
            {
                for (int i = 0; i < xs.Count; i++) graph.Add(new Vec3(xs[i], y, zs[j]));
            }
            for (int j = 0; j < zs.Count; j++)
            {
                for (int i = 0; i < xs.Count; i++)
                {
                    int n = j * xs.Count + i;
                    if (i + 1 < xs.Count) graph.Link(n, n + 1);
                    if (j + 1 < zs.Count) graph.Link(n, n + xs.Count);
                }
            }
            return graph;
        }

        /// <summary>
        /// La esquina más cercana al punto. Con <paramref name="sight"/>, la más cercana a la que se llega caminando
        /// derecho (prueba las <paramref name="candidates"/> más cercanas; si ninguna, la más cercana).
        /// </summary>
        public int Nearest(Vec3 point, ISightLine sight = null, float eyeHeight = 1.5f, int candidates = 5)
        {
            if (Nodes.Count == 0) return -1;
            var order = new List<int>(Nodes.Count);
            for (int i = 0; i < Nodes.Count; i++) order.Add(i);
            order.Sort((a, b) => (Nodes[a] - point).HorizontalLength.CompareTo((Nodes[b] - point).HorizontalLength));
            if (sight == null) return order[0];
            for (int k = 0; k < order.Count && k < candidates; k++)
            {
                if (sight.IsWalkable(point, Nodes[order[k]])) return order[k];
            }
            return order[0];
        }

        /// <summary>Camino más corto (A*) de una esquina a otra, con las dos puntas incluidas. Vacío si no hay.</summary>
        public List<int> Path(int from, int to)
        {
            var path = new List<int>();
            if (from < 0 || to < 0) return path;
            if (from == to)
            {
                path.Add(from);
                return path;
            }
            var cost = new float[Nodes.Count];
            var previous = new int[Nodes.Count];
            var closed = new bool[Nodes.Count];
            for (int i = 0; i < cost.Length; i++)
            {
                cost[i] = float.PositiveInfinity;
                previous[i] = -1;
            }
            cost[from] = 0f;
            var open = new List<int> { from };
            while (open.Count > 0)
            {
                int best = 0;
                for (int k = 1; k < open.Count; k++)
                {
                    if (Score(open[k], to, cost) < Score(open[best], to, cost)) best = k;
                }
                int current = open[best];
                open.RemoveAt(best);
                if (current == to) break;
                if (closed[current]) continue;
                closed[current] = true;
                foreach (int next in links[current])
                {
                    if (closed[next]) continue;
                    float step = cost[current] + (Nodes[next] - Nodes[current]).HorizontalLength;
                    if (step >= cost[next]) continue;
                    cost[next] = step;
                    previous[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            if (previous[to] < 0) return path;
            for (int n = to; n >= 0; n = previous[n]) path.Add(n);
            path.Reverse();
            return path;
        }

        /// <summary>Largo del camino (en metros) siguiendo los tramos.</summary>
        public float Length(List<int> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++) total += (Nodes[path[i]] - Nodes[path[i - 1]]).HorizontalLength;
            return total;
        }

        private float Score(int node, int goal, float[] cost) => cost[node] + (Nodes[goal] - Nodes[node]).HorizontalLength;
    }
}
