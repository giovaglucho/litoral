using System.IO;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp.Pruebas
{
    /// <summary>
    /// Texturas simples generadas por código (sin assets de terceros) para la prueba H1.1.
    /// </summary>
    internal static class ProceduralTextures
    {
        /// <summary>Fachada: 8×8 ventanas, cada celda = 3 m (la textura cubre 24 m).</summary>
        public static Texture2D Facade(string path, bool emission, int seed)
        {
            const int size = 512;
            const int cell = size / 8;
            var random = new System.Random(seed);
            var wall = new Color(0.92f, 0.92f, 0.92f);
            var glass = new Color(0.18f, 0.22f, 0.28f);
            var frame = new Color(0.55f, 0.55f, 0.55f);
            var lit = new Color(1f, 0.78f, 0.45f);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int cy = 0; cy < 8; cy++)
            for (int cx = 0; cx < 8; cx++)
            {
                bool on = random.NextDouble() < 0.3;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    bool inFrame = x >= 8 && x < 56 && y >= 12 && y < 54;
                    bool inGlass = x >= 11 && x < 53 && y >= 15 && y < 51;
                    Color c;
                    if (emission) c = inGlass && on ? lit : Color.black;
                    else c = inGlass ? glass : inFrame ? frame : wall * (0.97f + 0.03f * Mathf.PerlinNoise((cx * cell + x) * 0.05f, (cy * cell + y) * 0.05f));
                    pixels[(cy * cell + y) * size + cx * cell + x] = c;
                }
            }
            tex.SetPixels(pixels);
            return Save(path, tex, normalMap: false);
        }

        public static Texture2D Noise(string path, Color color, float variation, float frequency)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = TileableNoise(x, y, size, frequency) * 0.7f + TileableNoise(x, y, size, frequency * 4f) * 0.3f;
                pixels[y * size + x] = color * (1f - variation + 2f * variation * n);
            }
            tex.SetPixels(pixels);
            return Save(path, tex, normalMap: false);
        }

        /// <summary>Tramo de calle: u = 20 m a lo largo, v = 14 m de ancho.</summary>
        public static Texture2D Road(string path)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            var asphalt = new Color(0.2f, 0.2f, 0.21f);
            var paint = new Color(0.9f, 0.88f, 0.8f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                bool edge = Mathf.Abs(v - 0.06f) < 0.006f || Mathf.Abs(v - 0.94f) < 0.006f;
                bool center = Mathf.Abs(v - 0.5f) < 0.006f && Mathf.Repeat(u * 3f, 1f) < 0.5f;
                float n = TileableNoise(x, y, size, 24f);
                pixels[y * size + x] = edge || center ? paint * (0.9f + 0.1f * n) : asphalt * (0.85f + 0.3f * n);
            }
            tex.SetPixels(pixels);
            return Save(path, tex, normalMap: false);
        }

        /// <summary>Baldosas de 1 m; la textura cubre 4 m.</summary>
        public static Texture2D Paving(string path, Color color)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool grout = x % 64 < 2 || y % 64 < 2;
                float tile = 0.93f + 0.07f * Mathf.PerlinNoise(x / 64 * 3.1f, y / 64 * 1.7f);
                float n = TileableNoise(x, y, size, 32f);
                pixels[y * size + x] = grout ? color * 0.6f : color * tile * (0.95f + 0.1f * n);
            }
            tex.SetPixels(pixels);
            return Save(path, tex, normalMap: false);
        }

        /// <summary>Mapa de normales de olas suaves, repetible.</summary>
        public static Texture2D WaterNormal(string path)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            int[,] waves = { { 1, 2 }, { 3, -1 }, { -2, 5 }, { 7, 3 }, { 5, -9 }, { -11, 4 } };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float dx = 0f, dy = 0f;
                for (int i = 0; i < waves.GetLength(0); i++)
                {
                    float kx = waves[i, 0], ky = waves[i, 1];
                    float amplitude = 1f / (Mathf.Abs(kx) + Mathf.Abs(ky));
                    float phase = 2f * Mathf.PI * (kx * u + ky * v) + i * 1.7f;
                    float slope = Mathf.Cos(phase) * amplitude;
                    dx += slope * kx;
                    dy += slope * ky;
                }
                var n = new Vector3(-dx * 0.25f, -dy * 0.25f, 1f).normalized;
                pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            tex.SetPixels(pixels);
            return Save(path, tex, normalMap: true);
        }

        private static float TileableNoise(int x, int y, int size, float frequency)
        {
            // Ruido repetible: mezcla de cuatro muestras desplazadas un período.
            float fx = x / (float)size, fy = y / (float)size;
            float a = Mathf.PerlinNoise(fx * frequency, fy * frequency);
            float b = Mathf.PerlinNoise((fx - 1f) * frequency, fy * frequency);
            float c = Mathf.PerlinNoise(fx * frequency, (fy - 1f) * frequency);
            float d = Mathf.PerlinNoise((fx - 1f) * frequency, (fy - 1f) * frequency);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static Texture2D Save(string path, Texture2D tex, bool normalMap)
        {
            string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
