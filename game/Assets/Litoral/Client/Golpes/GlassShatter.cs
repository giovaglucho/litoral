using System.Collections.Generic;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Vidrio que estalla (MB.3): el panel se reemplaza por pedazos triangulares que salen despedidos hacia el lado
    /// contrario a quien golpea, caen y quedan en el piso hasta que el local reabre. La caída es una cuenta propia
    /// (sin el motor de física), así los pedazos no empujan al personaje ni frenan la cámara.
    /// </summary>
    public sealed class GlassShatter
    {
        private const float ShardsPerSquareMeter = 140f;
        private const int MinShards = 24, MaxShards = 90;
        private const float Gravity = 9.8f;
        private const float KickBackShare = 0.35f;
        private static readonly Color ShardColor = new Color(0.88f, 0.95f, 1f, 0.85f);
        private static Material shardMaterial;
        private static Material shardSource;

        private sealed class Shard
        {
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float FloorY;
            public bool Resting;
        }

        private readonly List<Shard> shards = new List<Shard>();
        private GameObject root;

        public bool Active => root != null;

        /// <summary>Rompe <paramref name="glass"/> (que se oculta) empujando los pedazos lejos de <paramref name="from"/>.</summary>
        public void Shatter(GameObject glass, Vector3 from, int seed)
        {
            Clear();
            Renderer renderer = glass.GetComponentInChildren<Renderer>();
            if (renderer == null) return;
            Bounds bounds = renderer.bounds;
            Material material = renderer.sharedMaterial;
            var random = new System.Random(seed);
            float R() => (float)random.NextDouble();

            root = new GameObject("Vidrio roto");
            root.transform.SetParent(glass.transform.parent, true);
            int layer = glass.layer;

            // El panel es fino en un eje: los pedazos salen por las otras dos caras.
            Vector3 size = bounds.size;
            int thin = size.x < size.y && size.x < size.z ? 0 : size.y < size.z ? 1 : 2;
            float area = thin == 0 ? size.y * size.z : thin == 1 ? size.x * size.z : size.x * size.y;
            int count = Mathf.Clamp(Mathf.RoundToInt(area * ShardsPerSquareMeter), MinShards, MaxShards);
            Vector3 normal = Vector3.zero;
            normal[thin] = 1f;
            if (Vector3.Dot(bounds.center - from, normal) < 0f) normal = -normal;
            float floor = FloorBelow(bounds);

            for (int i = 0; i < count; i++)
            {
                var point = new Vector3(
                    Mathf.Lerp(bounds.min.x, bounds.max.x, R()),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, R()),
                    Mathf.Lerp(bounds.min.z, bounds.max.z, R()));
                point[thin] = bounds.center[thin];
                var go = new GameObject("Pedazo", typeof(MeshFilter), typeof(MeshRenderer)) { layer = layer };
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(point, Quaternion.Euler(R() * 360f, R() * 360f, R() * 360f));
                go.GetComponent<MeshFilter>().sharedMesh = Triangle(0.03f + R() * 0.09f, random);
                var meshRenderer = go.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = ShardMaterial(material);
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Hacia afuera (lejos del golpe), un poco hacia arriba y abierto desde el centro del panel.
                Vector3 spread = (point - bounds.center) * 1.6f;
                spread[thin] = 0f;
                // Un tercio salta para el lado del golpe (rebota en la mano): así se ve aunque el panel esté acostado.
                bool kick = R() < KickBackShare;
                Vector3 push = kick ? -normal * (0.4f + R() * 0.9f) : normal * (1.2f + R() * 2.2f);
                Vector3 velocity = push + spread * (kick ? 2.2f : 1f) + Vector3.up * (kick ? 1.2f + R() * 1.8f : R() * 1.4f);
                shards.Add(new Shard
                {
                    Transform = go.transform,
                    Velocity = velocity,
                    Spin = new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f) * 1400f,
                    FloorY = floor + 0.005f + R() * 0.01f,
                });
            }
            glass.SetActive(false);
        }

        public void Update(float deltaTime)
        {
            foreach (Shard shard in shards)
            {
                if (shard.Resting) continue;
                shard.Velocity += Vector3.down * Gravity * deltaTime;
                Vector3 position = shard.Transform.position + shard.Velocity * deltaTime;
                shard.Transform.Rotate(shard.Spin * deltaTime, Space.Self);
                if (position.y <= shard.FloorY)
                {
                    position.y = shard.FloorY;
                    if (shard.Velocity.y < -1.5f)
                    {
                        // Un rebote chico y se desparrama.
                        shard.Velocity = new Vector3(shard.Velocity.x * 0.35f, -shard.Velocity.y * 0.2f, shard.Velocity.z * 0.35f);
                        shard.Spin *= 0.3f;
                    }
                    else
                    {
                        shard.Resting = true;
                        // Queda acostado en el piso.
                        Vector3 euler = shard.Transform.eulerAngles;
                        shard.Transform.rotation = Quaternion.Euler(90f, euler.y, 0f);
                    }
                }
                shard.Transform.position = position;
            }
        }

        public void Clear()
        {
            foreach (Shard shard in shards)
            {
                if (shard.Transform != null) Object.Destroy(shard.Transform.GetComponent<MeshFilter>().sharedMesh);
            }
            shards.Clear();
            if (root != null) Object.Destroy(root);
            root = null;
        }

        private static float FloorBelow(Bounds bounds)
        {
            Vector3 start = bounds.center + Vector3.up * 0.01f;
            RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = bounds.min.y - 1f;
            foreach (RaycastHit hit in hits)
            {
                // El primer piso que quede por debajo del panel (no la base de la vitrina misma si está arriba del suelo).
                if (hit.point.y < bounds.min.y - 0.05f && hit.normal.y > 0.7f && hit.point.y > best) best = hit.point.y;
            }
            return best;
        }

        /// <summary>
        /// Los pedazos usan una copia más blanca y brillante del vidrio: el vidrio entero casi no se ve y los
        /// pedazos chicos desaparecerían; con brillo agarran la luz como el vidrio roto de verdad.
        /// </summary>
        private static Material ShardMaterial(Material glass)
        {
            if (shardMaterial != null && shardSource == glass) return shardMaterial;
            shardSource = glass;
            shardMaterial = new Material(glass) { name = glass.name + " (pedazos)" };
            if (shardMaterial.HasProperty("_BaseColor")) shardMaterial.SetColor("_BaseColor", ShardColor);
            if (shardMaterial.HasProperty("_Color")) shardMaterial.SetColor("_Color", ShardColor);
            if (shardMaterial.HasProperty("_Smoothness")) shardMaterial.SetFloat("_Smoothness", 0.95f);
            if (shardMaterial.HasProperty("_Cull")) shardMaterial.SetFloat("_Cull", 0f);
            return shardMaterial;
        }

        /// <summary>Triángulo irregular de dos caras, de unos <paramref name="size"/> metros.</summary>
        private static Mesh Triangle(float size, System.Random random)
        {
            float R() => (float)random.NextDouble();
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(size * (0.6f + R() * 0.6f), 0f, size * (R() - 0.5f) * 0.6f);
            var c = new Vector3(size * (R() * 0.8f), 0f, size * (0.5f + R() * 0.7f));
            Vector3 center = (a + b + c) / 3f;
            var mesh = new Mesh { name = "Pedazo de vidrio" };
            mesh.vertices = new[] { a - center, b - center, c - center, a - center, c - center, b - center };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.zero, Vector2.up, Vector2.right };
            mesh.triangles = new[] { 0, 2, 1, 3, 5, 4 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
