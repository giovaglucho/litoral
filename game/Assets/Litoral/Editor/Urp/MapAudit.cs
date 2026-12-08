using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// Auditoría del mapa (MB.2): recorre a pie todo lo que el jugador puede alcanzar desde la entrada y en cada punto
    /// prueba lo que puede fallar: la cámara (personaje oculto, cámara metida en una pared), los pasillos más angostos
    /// que la regla del mundo, lo que se ve pero no tiene choque (se atraviesa) y las marcas a las que no se llega.
    /// Usa la misma cuenta que la cámara del juego (CameraArm). Sale un mapa de calor y una lista en JSON.
    /// Uso: Unity -batchmode -executeMethod Litoral.Editor.Urp.MapAudit.Run -salida &lt;carpeta&gt;
    /// </summary>
    public static class MapAudit
    {
        private const float Cell = 0.25f;
        /// <summary>Regla del mundo para lo que viene: los pasos por donde se camina miden al menos esto.</summary>
        private const float MinPassage = 2.4f;
        /// <summary>Un tramo angosto cuenta como pasillo si es más largo que esto (una puerta, una ventanilla o el hueco
        /// entre dos muebles no lo son; ahí manda la prueba de la cámara).</summary>
        private const float PassageLength = 3.0f;
        private const float StepOffset = 0.35f;
        private const float SlopeNormalY = 0.69f;
        private const int ProbeLayer = 30;

        // Mismos valores que la cámara del juego (ShoulderCamera).
        private const float PivotHeight = 1.7f;
        private const float Distance = 2.2f, Shoulder = 0.45f;
        private const float InteriorDistance = 1.6f, InteriorShoulder = 0.3f;
        private const float MinPitch = -30f, LookUpFactor = 0.7f, MinHeightAboveFeet = 0.35f;
        private const float CameraRadius = 0.18f;
        private static float hideDistance = 0.35f; // igual que ShoulderCamera.hideCharacterDistance
        private static Vector2? probeLog;
        private static readonly float[] Pitches = { 8f, 40f, -25f };
        private const int Yaws = 16;
        /// <summary>Si el personaje está oculto y hay una pared a menos de esto de la cámara, se ve la pared.</summary>
        private const float WallInFace = 1.5f;
        /// <summary>Si el personaje tiene una pared a menos de esto adelante, la está mirando a propósito.</summary>
        private const float FacingWall = 1.2f;

        private struct Node
        {
            public int X, Z;
            public float Y;
            public bool Interior;
            public float Width;
            public int Hidden;      // vistas (de 16, mirando derecho) con la pared en la cara
            public float MinArm;
            public bool CameraInside;
            public string WalkThrough;
            public bool Flag(int category) => category switch
            {
                0 => Hidden > 0,
                1 => CameraInside,
                2 => Width < MinPassage,
                _ => WalkThrough != null,
            };
        }

        private static readonly string[] Categories = { "pared-en-la-cara", "camara-metida", "paso-angosto", "se-atraviesa" };

        [MenuItem("Litoral/Auditar el mapa")]
        public static void RunFromMenu() => Audit("../builds/auditoria");

        public static void Run()
        {
            string hide = Argument("-ocultar");
            if (hide != null) hideDistance = float.Parse(hide, CultureInfo.InvariantCulture);
            string probe = Argument("-sonda");
            if (probe != null)
            {
                string[] parts = probe.Split(',');
                probeLog = new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
            }
            Audit(Argument("-salida") ?? "../builds/auditoria");
        }

        private static void Audit(string folder)
        {
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene(NeighborhoodSceneBuilder.ScenePath);
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementDataBuilder.AssetPath);
            float radius = movement.Radius, height = movement.StandingHeight;

            // "-lugar parador": el Parador (H3.2), que está lejos en la misma escena y se recorre aparte.
            bool parador = Argument("-lugar") == "parador";
            GameObject neighborhood = GameObject.Find(parador ? "Parador" : "Barrio");
            var doors = new HashSet<Collider>();
            foreach (FixtureView fixture in Object.FindObjectsByType<FixtureView>(FindObjectsSortMode.None))
            {
                if (fixture.Blocker != null) doors.Add(fixture.Blocker);
            }
            var volumes = Object.FindObjectsByType<InteriorVolume>(FindObjectsSortMode.None);
            List<string> probes = AddProbes();
            Physics.SyncTransforms();

            int characters = LayerMask.NameToLayer(CameraLayers.Characters);
            int solid = ~(Physics.IgnoreRaycastLayer | 1 << characters | 1 << ProbeLayer);
            int blocking = CameraLayers.Blocking & ~(1 << ProbeLayer);

            Bounds world = parador ? ParadorBounds(neighborhood) : WorldBounds();
            Transform entry = Mark(neighborhood, parador ? "Parador_Llegada" : "Entrada");
            var nodes = new List<Node>();
            var index = new Dictionary<(long, int), int>();
            var columns = new Dictionary<long, float[]>();
            var queue = new Queue<int>();
            var buffer = new RaycastHit[64];
            var overlaps = new Collider[32];
            string lastBlock = null;

            float[] Floors(int x, int z)
            {
                long key = Key(x, z);
                if (columns.TryGetValue(key, out float[] found)) return found;
                var origin = new Vector3(x * Cell, world.max.y + 1f, z * Cell);
                // Raycast de a una superficie por vez: RaycastAll da un solo choque por objeto y el Puente, por ejemplo,
                // es un solo objeto con el tablero debajo del travesaño del pilón.
                var floors = new List<float>();
                float bottom = world.min.y - 1f;
                Vector3 from = origin;
                while (from.y > bottom && Physics.Raycast(from, Vector3.down, out RaycastHit hit, from.y - bottom, solid, QueryTriggerInteraction.Ignore))
                {
                    from = hit.point + Vector3.down * 0.02f;
                    if (hit.normal.y < SlopeNormalY || doors.Contains(hit.collider)) continue;
                    float y = hit.point.y;
                    if (!Free(new Vector3(origin.x, y, origin.z))) continue;
                    bool near = false;
                    foreach (float other in floors) near |= Mathf.Abs(other - y) < 0.1f;
                    if (!near) floors.Add(y);
                }
                floors.Sort();
                columns[key] = floors.ToArray();
                return columns[key];
            }

            bool Free(Vector3 feet)
            {
                Vector3 bottom = feet + Vector3.up * (StepOffset + radius + 0.02f), top = feet + Vector3.up * (height - radius);
                int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, solid, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (!doors.Contains(overlaps[i]))
                    {
                        lastBlock = overlaps[i].name;
                        if (probeLog != null && Mathf.Abs(feet.x - probeLog.Value.x) < 0.6f && Mathf.Abs(feet.z - probeLog.Value.y) < 0.6f)
                        {
                            var report = new StringBuilder($"[Litoral] Sonda: piso {Format(feet)} tapado por {lastBlock}:");
                            foreach (Vector3 dir in new[] { Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                            {
                                foreach (float h in new[] { 0.4f, 1.0f, 1.7f })
                                {
                                    if (Physics.Raycast(feet + Vector3.up * (dir == Vector3.up ? 0.05f : h), dir, out RaycastHit hit, 3f, solid, QueryTriggerInteraction.Ignore))
                                        report.Append($" [{dir} h{F(h)} -> {hit.collider.name} {Format(hit.point)} n{Format(hit.normal)}]");
                                    if (dir == Vector3.up) break;
                                }
                            }
                            Debug.Log(report.ToString());
                        }
                        return false;
                    }
                }
                return true;
            }

            bool Passable(Vector3 from, Vector3 to)
            {
                Vector3 bottom = from + Vector3.up * (StepOffset + radius + 0.02f), top = from + Vector3.up * (height - radius);
                Vector3 step = new Vector3(to.x - from.x, 0f, to.z - from.z);
                int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, step.normalized, buffer, step.magnitude, solid, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (buffer[i].distance > 0f && !doors.Contains(buffer[i].collider)) { lastBlock = buffer[i].collider.name + " a " + F(buffer[i].distance) + " en " + Format(buffer[i].point); return false; }
                }
                return true;
            }

            int Visit(int x, int z, float y)
            {
                var key = (Key(x, z), Mathf.RoundToInt(y * 10f));
                if (index.TryGetValue(key, out int existing)) return existing;
                index[key] = nodes.Count;
                nodes.Add(new Node { X = x, Z = z, Y = y });
                queue.Enqueue(nodes.Count - 1);
                return nodes.Count - 1;
            }

            // 1. A pie desde la entrada: escalones de hasta StepOffset, caídas de cualquier altura.
            int startX = Mathf.RoundToInt(entry.position.x / Cell), startZ = Mathf.RoundToInt(entry.position.z / Cell);
            float startY = float.NaN;
            foreach (float y in Floors(startX, startZ))
            {
                if (y <= entry.position.y + 0.5f) startY = y;
            }
            if (float.IsNaN(startY)) throw new System.InvalidOperationException("[Litoral] La entrada no tiene piso");
            Visit(startX, startZ, startY);
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                Node node = nodes[queue.Dequeue()];
                var here = new Vector3(node.X * Cell, node.Y, node.Z * Cell);
                for (int d = 0; d < 4; d++)
                {
                    int x = node.X + dx[d], z = node.Z + dz[d];
                    var there = new Vector3(x * Cell, 0f, z * Cell);
                    if (!world.Contains(new Vector3(there.x, world.center.y, there.z))) continue;
                    float landing = float.NaN;
                    foreach (float y in Floors(x, z))
                    {
                        if (y <= node.Y + StepOffset) landing = y;
                    }
                    if (float.IsNaN(landing))
                    {
                        if (probeLog != null && Mathf.Abs(there.x - probeLog.Value.x) < 1f && Mathf.Abs(there.z - probeLog.Value.y) < 1f)
                            Debug.Log($"[Litoral] Sonda: de {Format(here)} a ({F(there.x)}, {F(there.z)}) sin piso; pisos [{string.Join(", ", Floors(x, z))}] {lastBlock}");
                        continue;
                    }
                    if (!Passable(here, there))
                    {
                        if (probeLog != null && Mathf.Abs(there.x - probeLog.Value.x) < 1f && Mathf.Abs(there.z - probeLog.Value.y) < 1f)
                            Debug.Log($"[Litoral] Sonda: de {Format(here)} a ({F(there.x)}, {F(there.z)}) choca con {lastBlock}");
                        continue;
                    }
                    Visit(x, z, landing);
                }
                if (nodes.Count % 100000 == 0) Debug.Log($"[Litoral] Auditoría: {nodes.Count} puntos caminables…");
            }
            Debug.Log($"[Litoral] Auditoría: {nodes.Count} puntos caminables ({nodes.Count * Cell * Cell:0} m²)");

            // 2. En cada punto: ancho del paso, cámara y lo que se atraviesa.
            var walkThrough = new Dictionary<string, int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                Node node = nodes[i];
                var feet = new Vector3(node.X * Cell, node.Y, node.Z * Cell);
                node.Width = PassageWidth(feet, solid, doors, buffer);
                node.Interior = false;
                foreach (InteriorVolume volume in volumes) node.Interior |= volume.Contains(feet + Vector3.up);
                if (Physics.CheckSphere(feet + Vector3.up * PivotHeight, Distance + 0.4f, blocking, QueryTriggerInteraction.Ignore))
                {
                    AuditCamera(ref node, feet, blocking, buffer);
                }
                else node.MinArm = Distance;
                int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (radius + 0.05f), feet + Vector3.up * (height - radius),
                    radius, overlaps, 1 << ProbeLayer, QueryTriggerInteraction.Collide);
                if (count > 0)
                {
                    node.WalkThrough = overlaps[0].name;
                    walkThrough.TryGetValue(node.WalkThrough, out int seen);
                    walkThrough[node.WalkThrough] = seen + 1;
                }
                nodes[i] = node;
                if (i % 100000 == 0 && i > 0) Debug.Log($"[Litoral] Auditoría: cámara en {i}/{nodes.Count}…");
            }

            // 3. Marcas del modelo a las que no se llega caminando.
            var grid = new Dictionary<long, List<int>>();
            for (int i = 0; i < nodes.Count; i++)
            {
                long key = Key(nodes[i].X, nodes[i].Z);
                if (!grid.TryGetValue(key, out List<int> list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
            var unreachable = new List<string>();
            foreach (Transform child in neighborhood.GetComponentsInChildren<Transform>())
            {
                if (!child.name.StartsWith("Marca_")) continue;
                if (parador && !ParadorMustReach(child.name)) continue;
                if (!Near(child.position, grid, nodes, 1.2f, 1.6f)) unreachable.Add($"{child.name} {Format(child.position)}");
            }

            RemoveProbes(probes);
            Write(folder, nodes, walkThrough, unreachable, safeSpots: !parador);
        }

        private static float PassageWidth(Vector3 feet, int mask, HashSet<Collider> doors, RaycastHit[] buffer)
        {
            float narrowest = float.MaxValue;
            for (int a = 0; a < 4; a++)
            {
                float angle = a * 45f * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = 0f;
                foreach (float sign in new[] { 1f, -1f })
                {
                    float nearest = 6f;
                    foreach (float h in new[] { 1.0f, 1.7f })
                    {
                        int count = Physics.RaycastNonAlloc(feet + Vector3.up * h, direction * sign, buffer, 6f, mask, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < count; i++)
                        {
                            if (!doors.Contains(buffer[i].collider)) nearest = Mathf.Min(nearest, buffer[i].distance);
                        }
                    }
                    width += nearest;
                }
                narrowest = Mathf.Min(narrowest, width);
            }
            return narrowest;
        }

        private static void AuditCamera(ref Node node, Vector3 feet, int mask, RaycastHit[] buffer)
        {
            Vector3 pivot = feet + Vector3.up * PivotHeight;
            node.MinArm = Distance;
            if (Physics.CheckSphere(pivot, CameraRadius, mask, QueryTriggerInteraction.Ignore)) node.CameraInside = true;
            float baseLength = node.Interior ? InteriorDistance : Distance;
            float side = node.Interior ? InteriorShoulder : Shoulder;
            foreach (float pitch in Pitches)
            {
                float length = baseLength;
                if (pitch < 0f) length *= Mathf.Lerp(1f, LookUpFactor, pitch / MinPitch);
                for (int y = 0; y < Yaws; y++)
                {
                    Quaternion rotation = Quaternion.Euler(pitch, y * 360f / Yaws, 0f);
                    float arm = CameraArm.Solve(pivot, feet.y, rotation, length, side, MinHeightAboveFeet, CameraRadius, mask,
                        null, buffer, out Vector3 direction);
                    node.MinArm = Mathf.Min(node.MinArm, arm);
                    // "Se ve la pared": el personaje queda oculto y además lo que hay adelante está pegado a la cámara.
                    // (De espaldas contra una pared el personaje también se oculta, pero se ve todo lo de adelante.)
                    // Mirando de frente a una pared pegada (metido en una esquina) es elección del jugador: no cuenta.
                    if (pitch == Pitches[0] && arm < hideDistance &&
                        !Physics.Raycast(pivot, rotation * Vector3.forward, FacingWall, mask, QueryTriggerInteraction.Ignore))
                    {
                        Vector3 eye = pivot + direction * arm;
                        if (Physics.Raycast(eye, rotation * Vector3.forward, out RaycastHit ahead, WallInFace, mask, QueryTriggerInteraction.Ignore))
                        {
                            node.Hidden++;
                            if (probeLog != null && Mathf.Abs(feet.x - probeLog.Value.x) < 0.2f && Mathf.Abs(feet.z - probeLog.Value.y) < 0.2f)
                                Debug.Log($"[Litoral] Sonda cámara {Format(feet)} giro {y * 360f / Yaws}: brazo {F(arm)}, ojo {Format(eye)}, adelante {ahead.collider.name} a {F(ahead.distance)} en {Format(ahead.point)} n{Format(ahead.normal)}");
                        }
                    }
                    if (Physics.CheckSphere(pivot + direction * arm, 0.1f, mask, QueryTriggerInteraction.Ignore)) node.CameraInside = true;
                }
            }
        }

        /// <summary>Lo que se ve pero no choca: se le pone un choque de prueba (capa aparte) que después se saca.</summary>
        private static List<string> AddProbes()
        {
            var added = new List<string>();
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                GameObject owner = renderer.gameObject;
                if (owner.GetComponent<Collider>() != null || owner.GetComponentInParent<CharacterController>() != null) continue;
                var filter = owner.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || renderer.bounds.size.y < 0.25f) continue;
                if (owner.name.StartsWith("Agua") || owner.name.Contains("Rio")) continue;
                // Copas de los árboles: se atraviesan a propósito (el tronco choca con Invisible_Troncos).
                if (owner.name.StartsWith("Arboles")) continue;
                var probe = new GameObject("Prueba " + owner.name);
                probe.transform.SetParent(owner.transform, false);
                probe.layer = ProbeLayer;
                probe.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                probe.name = Path(owner.transform);
                added.Add(probe.name);
            }
            return added;
        }

        private static void RemoveProbes(List<string> names)
        {
            foreach (MeshCollider probe in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (probe.gameObject.layer == ProbeLayer) Object.DestroyImmediate(probe.gameObject);
            }
        }

        private static string Path(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent) path = parent.name + "/" + path;
            return path;
        }

        private static Bounds WorldBounds()
        {
            Bounds bounds = default;
            bool first = true;
            foreach (Collider collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (collider.isTrigger) continue;
                if (first) bounds = collider.bounds;
                else bounds.Encapsulate(collider.bounds);
                first = false;
            }
            return bounds;
        }

        private static bool Near(Vector3 point, Dictionary<long, List<int>> grid, List<Node> nodes, float horizontal, float vertical)
        {
            int cx = Mathf.RoundToInt(point.x / Cell), cz = Mathf.RoundToInt(point.z / Cell), reach = Mathf.CeilToInt(horizontal / Cell);
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                for (int z = cz - reach; z <= cz + reach; z++)
                {
                    if (!grid.TryGetValue(Key(x, z), out List<int> list)) continue;
                    foreach (int i in list)
                    {
                        if (Mathf.Abs(nodes[i].Y - point.y) <= vertical) return true;
                    }
                }
            }
            return false;
        }

        public const string SafeSpotsAsset = "Assets/Litoral/Resources/" + Litoral.Client.Pruebas.SafeSpots.ResourcePath + ".bytes";

        /// <summary>
        /// Los puntos caminables que caen justo en metros enteros (la auditoría ya probó que ahí entra el cuerpo),
        /// con el piso más alto de cada uno: el teletransporte de prueba y el fin del vuelo apoyan los pies ahí.
        /// </summary>
        private static void WriteSafeSpots(List<Node> nodes)
        {
            int perMeter = Mathf.RoundToInt(1f / Cell);
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            foreach (Node node in nodes)
            {
                if (Mod(node.X, perMeter) != 0 || Mod(node.Z, perMeter) != 0) continue;
                int x = node.X / perMeter, z = node.Z / perMeter;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
            }
            int width = maxX - minX + 1, depth = maxZ - minZ + 1;
            var heights = new short[width * depth];
            for (int i = 0; i < heights.Length; i++) heights[i] = Litoral.Client.Pruebas.SafeSpots.Empty;
            int count = 0;
            foreach (Node node in nodes)
            {
                if (Mod(node.X, perMeter) != 0 || Mod(node.Z, perMeter) != 0) continue;
                int at = (node.Z / perMeter - minZ) * width + (node.X / perMeter - minX);
                short h = (short)Mathf.RoundToInt(node.Y * 100f);
                if (heights[at] == Litoral.Client.Pruebas.SafeSpots.Empty) count++;
                if (heights[at] == Litoral.Client.Pruebas.SafeSpots.Empty || h > heights[at]) heights[at] = h;
            }
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SafeSpotsAsset));
            File.WriteAllBytes(SafeSpotsAsset, Litoral.Client.Pruebas.SafeSpots.Encode(minX, minZ, width, depth, heights));
            AssetDatabase.ImportAsset(SafeSpotsAsset);
            Debug.Log($"[Litoral] Lugares seguros: {count} puntos en {SafeSpotsAsset}");
        }

        private static int Mod(int value, int by) => ((value % by) + by) % by;

        /// <summary>El Parador: el predio y su pedazo de ruta (marcas Parador_Zona_Min/Max), sin el campo que lo rodea.</summary>
        private static Bounds ParadorBounds(GameObject root)
        {
            Vector3 a = Mark(root, "Parador_Zona_Min").position, b = Mark(root, "Parador_Zona_Max").position;
            var bounds = new Bounds((a + b) / 2f, Vector3.zero);
            bounds.Encapsulate(new Vector3(a.x, a.y - 5f, a.z));
            bounds.Encapsulate(new Vector3(b.x, b.y + 10f, b.z));
            return bounds;
        }

        /// <summary>Marcas del Parador a las que el jugador tiene que llegar (no las esquinas, las luces, los autos ni Cacho).</summary>
        private static bool ParadorMustReach(string name)
        {
            foreach (string skip in new[] { "_Zona_", "_Interior_", "_Luz_", "_Neon", "_Origen", "_Salida_", "_Auto_", "_Cacho", "_Parrilla" })
            {
                if (name.Contains(skip)) return false;
            }
            return true;
        }

        private static void Write(string folder, List<Node> nodes, Dictionary<string, int> walkThrough, List<string> unreachable,
            bool safeSpots = true)
        {
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            foreach (Node node in nodes)
            {
                minX = Mathf.Min(minX, node.X); maxX = Mathf.Max(maxX, node.X);
                minZ = Mathf.Min(minZ, node.Z); maxZ = Mathf.Max(maxZ, node.Z);
            }
            int width = maxX - minX + 1, depth = maxZ - minZ + 1;
            // Un código por celda (la peor de los pisos de esa celda): lo lee tools/auditoria_hoja.py.
            var cells = new byte[width * depth];
            foreach (Node node in nodes)
            {
                byte code = 1;
                if (node.Interior) code = 2;
                if (node.Flag(2)) code = 3;
                if (node.Flag(0)) code = (byte)(node.Hidden >= 4 ? 5 : 4);
                if (node.Flag(1)) code = 6;
                if (node.Flag(3)) code = 7;
                int at = (node.Z - minZ) * width + (node.X - minX);
                if (code > cells[at]) cells[at] = code;
            }
            File.WriteAllBytes(System.IO.Path.Combine(folder, "celdas.bin"), cells);
            if (safeSpots) WriteSafeSpots(nodes);

            var json = new StringBuilder();
            json.Append("{\n");
            json.Append($"  \"celda\": {F(Cell)}, \"origenX\": {F(minX * Cell)}, \"origenZ\": {F(minZ * Cell)}, \"ancho\": {width}, \"alto\": {depth},\n");
            json.Append($"  \"ocultarPersonaje\": {F(hideDistance)}, \"pasoMinimo\": {F(MinPassage)},\n");
            json.Append($"  \"caminable\": {F(nodes.Count * Cell * Cell)},\n");
            var summary = new StringBuilder();
            json.Append("  \"problemas\": [\n");
            bool firstItem = true;
            for (int category = 0; category < Categories.Length; category++)
            {
                List<List<int>> clusters = Clusters(nodes, category);
                int kept = 0;
                foreach (List<int> cluster in clusters)
                {
                    float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue, y = 0f, arm = Distance;
                    int hidden = 0, interior = 0;
                    string what = null;
                    foreach (int i in cluster)
                    {
                        Node n = nodes[i];
                        x0 = Mathf.Min(x0, n.X * Cell); x1 = Mathf.Max(x1, n.X * Cell);
                        z0 = Mathf.Min(z0, n.Z * Cell); z1 = Mathf.Max(z1, n.Z * Cell);
                        y += n.Y; arm = Mathf.Min(arm, n.MinArm); hidden = Mathf.Max(hidden, n.Hidden);
                        if (n.Interior) interior++;
                        what ??= n.WalkThrough;
                    }
                    float length = Mathf.Max(x1 - x0, z1 - z0) + Cell;
                    if (category == 2 && length < PassageLength) continue; // puertas y esquinas de muebles
                    kept++;
                    if (!firstItem) json.Append(",\n");
                    firstItem = false;
                    json.Append($"    {{\"tipo\": \"{Categories[category]}\", \"x0\": {F(x0)}, \"z0\": {F(z0)}, \"x1\": {F(x1)}, \"z1\": {F(z1)}, " +
                        $"\"y\": {F(y / cluster.Count)}, \"puntos\": {cluster.Count}, \"adentro\": {(interior * 2 > cluster.Count ? "true" : "false")}, " +
                        $"\"brazoMinimo\": {F(arm)}, \"vistasOcultas\": {hidden}, \"que\": \"{Escape(what)}\"}}");
                }
                summary.Append($"{Categories[category]}: {kept} zonas; ");
            }
            json.Append("\n  ],\n  \"seAtraviesa\": {");
            bool first = true;
            foreach (KeyValuePair<string, int> pair in walkThrough)
            {
                json.Append(first ? "\n" : ",\n").Append($"    \"{Escape(pair.Key)}\": {pair.Value}");
                first = false;
            }
            json.Append("\n  },\n  \"marcasSinLlegar\": [");
            for (int i = 0; i < unreachable.Count; i++) json.Append(i == 0 ? "\n" : ",\n").Append($"    \"{Escape(unreachable[i])}\"");
            json.Append("\n  ]\n}\n");
            File.WriteAllText(System.IO.Path.Combine(folder, "auditoria.json"), json.ToString());
            Debug.Log($"[Litoral] Auditoría lista: {summary}marcas sin llegar: {unreachable.Count}. En {folder}");
        }

        private static List<List<int>> Clusters(List<Node> nodes, int category)
        {
            var flagged = new Dictionary<long, List<int>>();
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!nodes[i].Flag(category)) continue;
                long key = Key(nodes[i].X, nodes[i].Z);
                if (!flagged.TryGetValue(key, out List<int> list)) flagged[key] = list = new List<int>();
                list.Add(i);
            }
            var clusters = new List<List<int>>();
            var seen = new HashSet<long>();
            foreach (long start in flagged.Keys)
            {
                if (!seen.Add(start)) continue;
                var cluster = new List<int>();
                var stack = new Stack<long>();
                stack.Push(start);
                while (stack.Count > 0)
                {
                    long key = stack.Pop();
                    cluster.AddRange(flagged[key]);
                    int x = (int)(key >> 32) - (1 << 20), z = (int)(key & 0xFFFFFFFF) - (1 << 20);
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        for (int oz = -1; oz <= 1; oz++)
                        {
                            long next = Key(x + ox, z + oz);
                            if (flagged.ContainsKey(next) && seen.Add(next)) stack.Push(next);
                        }
                    }
                }
                clusters.Add(cluster);
            }
            return clusters;
        }

        private static long Key(int x, int z) => ((long)(x + (1 << 20)) << 32) | (uint)(z + (1 << 20));

        private static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Format(Vector3 v) => $"({F(v.x)}, {F(v.y)}, {F(v.z)})";

        private static string Escape(string text) => text == null ? "" : text.Replace("\\", "/").Replace("\"", "'");

        private static Transform Mark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>())
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] Falta la marca " + name);
        }

        private static string Argument(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }
    }
}
