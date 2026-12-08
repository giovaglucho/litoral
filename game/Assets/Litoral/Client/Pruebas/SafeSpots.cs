using System.IO;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Lugares a los que se llega a pie, cada 1 m, con la altura del piso. Los escribe la auditoría del mapa
    /// (tools/auditar-mapa.ps1) en Resources/Pruebas/LugaresSeguros.bytes. Sirven para que el teletransporte
    /// y el fin del vuelo nunca dejen al personaje en un techo, adentro de una pared o en el agua.
    /// </summary>
    public sealed class SafeSpots
    {
        public const string ResourcePath = "Pruebas/LugaresSeguros";
        public const short Empty = short.MinValue;

        private readonly int originX, originZ, width, depth;
        private readonly short[] heights;

        private SafeSpots(int originX, int originZ, int width, int depth, short[] heights)
        {
            this.originX = originX;
            this.originZ = originZ;
            this.width = width;
            this.depth = depth;
            this.heights = heights;
        }

        /// <summary>Formato: origen x, origen z, ancho, largo (enteros, en metros) y la altura de cada celda en cm.</summary>
        public static byte[] Encode(int originX, int originZ, int width, int depth, short[] heights)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(originX);
            writer.Write(originZ);
            writer.Write(width);
            writer.Write(depth);
            foreach (short h in heights) writer.Write(h);
            writer.Flush();
            return stream.ToArray();
        }

        public static SafeSpots Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null) return null;
            using var reader = new BinaryReader(new MemoryStream(asset.bytes));
            int ox = reader.ReadInt32(), oz = reader.ReadInt32(), w = reader.ReadInt32(), d = reader.ReadInt32();
            var heights = new short[w * d];
            for (int i = 0; i < heights.Length; i++) heights[i] = reader.ReadInt16();
            return new SafeSpots(ox, oz, w, d, heights);
        }

        /// <summary>
        /// El lugar caminable más cercano a <paramref name="point"/> en el plano. Si hay varios a la misma distancia,
        /// gana el de altura más parecida.
        /// </summary>
        public bool Nearest(Vector3 point, float maxRadius, out Vector3 spot)
        {
            spot = point;
            int cx = Mathf.RoundToInt(point.x) - originX, cz = Mathf.RoundToInt(point.z) - originZ;
            float best = float.MaxValue;
            int limit = Mathf.CeilToInt(maxRadius);
            for (int ring = 0; ring <= limit; ring++)
            {
                if (ring - 1 > Mathf.Sqrt(best)) break;
                for (int dz = -ring; dz <= ring; dz++)
                {
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= width || z >= depth) continue;
                        short h = heights[z * width + x];
                        if (h == Empty) continue;
                        var candidate = new Vector3(x + originX, h / 100f, z + originZ);
                        float flat = (candidate.x - point.x) * (candidate.x - point.x) + (candidate.z - point.z) * (candidate.z - point.z);
                        float score = flat + 0.01f * Mathf.Abs(candidate.y - point.y);
                        if (score < best)
                        {
                            best = score;
                            spot = candidate;
                        }
                    }
                }
            }
            return best < float.MaxValue;
        }
    }
}
