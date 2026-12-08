using System.IO;
using Litoral.Client.Parador;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H3.2: el Parador en la misma escena que la Ciudad, lejos (más allá del alcance de la cámara y de la niebla), para que
    /// el jugador y todos los sistemas sigan siendo los mismos al viajar. El modelo sale de tools/blender/parador.py; acá se
    /// ponen Cacho, un parroquiano, los autos estacionados en la playa, las luces y el punto de llegada a la Ciudad.
    /// </summary>
    public static class ParadorSceneBuilder
    {
        /// <summary>Dónde queda la esquina sudoeste del predio (lejos de la Ciudad: a más de 4 km).</summary>
        public static readonly Vector3 Offset = new Vector3(-3000f, 0f, -3000f);

        public sealed class Parts
        {
            public GameObject Root;
            public Transform Origin, Arrival, ExitMin, ExitMax, ZoneMin, ZoneMax, Counter, Respawn, InteriorMin, InteriorMax;
            public Transform PassPoint, CityArrival;
            public Transform Computer, RouletteSeat;
            public RouletteWheel Wheel;
        }

        private const string ArtFolder = "Assets/Litoral/Art/Propio/Cordon/Parador";

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SceneMaterials materials)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.ParadorPrefabPath)
                ?? throw new System.InvalidOperationException("[Litoral] Falta el Parador (tools/modelar.ps1 -Que parador)");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            root.name = "Parador";
            root.transform.position = Offset;
            var parts = new Parts
            {
                Root = root,
                Origin = Mark(root, "Parador_Origen"),
                Arrival = Mark(root, "Parador_Llegada"),
                ExitMin = Mark(root, "Parador_Salida_Min"),
                ExitMax = Mark(root, "Parador_Salida_Max"),
                ZoneMin = Mark(root, "Parador_Zona_Min"),
                ZoneMax = Mark(root, "Parador_Zona_Max"),
                Counter = Mark(root, "Parador_Barra"),
                Respawn = Mark(root, "Parador_Reaparicion"),
                InteriorMin = Mark(root, "Parador_Interior_Min"),
                InteriorMax = Mark(root, "Parador_Interior_Max"),
                Computer = Mark(root, "Parador_Computadora"),
                RouletteSeat = Mark(root, "Parador_Ruleta"),
            };
            parts.Wheel = Wheel(root.transform, Mark(root, "Parador_Rueda").position, materials);

            // Cacho detrás de la barra (mira al salón) y un parroquiano acodado del otro lado.
            Person(root.transform, characterPrefab, "Cacho", Mark(root, "Parador_Cacho").position, 180f,
                materials.Tinted("Ropa_Cacho", new Color(0.95f, 0.9f, 0.75f)));
            Vector3 barra = parts.Counter.position;
            Person(root.transform, characterPrefab, "Parroquiano", barra + new Vector3(-3.4f, 0f, 0.15f), 20f,
                materials.Tinted("Ropa_Parroquiano", new Color(0.45f, 0.55f, 0.4f)));

            // Autos estacionados en la playa (miran al este), con su caja de choque.
            var car = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.CarPrefabPath);
            if (car != null)
            {
                var cars = new GameObject("Autos estacionados").transform;
                cars.SetParent(root.transform, false);
                for (int i = 1; HasMark(root, $"Parador_Auto_{i}"); i++)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(car, cars);
                    instance.name = $"Auto {i}";
                    instance.transform.SetPositionAndRotation(Mark(root, $"Parador_Auto_{i}").position, Quaternion.Euler(0f, 90f, 0f));
                    AddBox(instance);
                    instance.isStatic = true;
                }
            }

            // Luces: el salón y la barra cálidos, la timba roja, la galería y el surtidor; el neón rojo del frente.
            var lights = new GameObject("Luces del Parador").transform;
            lights.SetParent(root.transform, false);
            int shadows = 0;
            foreach (Transform mark in root.GetComponentsInChildren<Transform>(true))
            {
                if (!mark.name.StartsWith("Marca_Parador_Luz_")) continue;
                bool timba = mark.name.Contains("_Timba_");
                bool inside = timba || mark.name.Contains("_Salon_") || mark.name.Contains("_Barra_");
                var light = new GameObject(mark.name.Substring("Marca_".Length)).AddComponent<Light>();
                light.transform.SetParent(lights, false);
                light.transform.position = mark.position;
                light.type = LightType.Point;
                light.range = inside ? 9f : 7f;
                light.intensity = timba ? 2.4f : inside ? 2.0f : 1.4f;
                light.color = timba ? new Color(1f, 0.32f, 0.24f) : new Color(1f, 0.8f, 0.58f);
                light.shadows = inside && shadows < 2 ? LightShadows.Soft : LightShadows.None;
                if (light.shadows != LightShadows.None) shadows++;
            }
            var neon = new GameObject("Neon del bar").AddComponent<Light>();
            neon.transform.SetParent(lights, false);
            neon.transform.position = Mark(root, "Parador_Neon").position;
            neon.type = LightType.Point;
            neon.range = 6f;
            neon.intensity = 2.2f;
            neon.color = new Color(1f, 0.15f, 0.1f);
            // El brillo verde del monitor de la computadora (para encontrarla en el rincón)
            var monitorGlow = new GameObject("Brillo de la computadora").AddComponent<Light>();
            monitorGlow.transform.SetParent(lights, false);
            monitorGlow.transform.position = parts.Computer.position + new Vector3(0f, 1.25f, 0.9f);
            monitorGlow.type = LightType.Point;
            monitorGlow.range = 3f;
            monitorGlow.intensity = 1.2f;
            monitorGlow.color = new Color(0.45f, 1f, 0.55f);

            // La punta del Puente del lado del Cordón: donde se ofrece ir al Parador y donde se llega al volver.
            Vector3 a = NeighborhoodMark(neighborhood, "Paso_A").position;
            Vector3 b = NeighborhoodMark(neighborhood, "Paso_B").position;
            Vector3 outside = NeighborhoodMark(neighborhood, "Paso_Afuera").position;
            Vector3 middle = (a + b) / 2f;
            Vector3 along = (b - a);
            along.y = 0f;
            Vector3 normal = Vector3.Cross(Vector3.up, along).normalized;
            if (Vector3.Dot(normal, outside - middle) < 0f) normal = -normal;
            parts.PassPoint = Point("Punta del Puente (Cordón)", middle + normal * 6f);
            Vector3 arrive = middle + normal * 12f;
            Physics.SyncTransforms();
            if (Physics.Raycast(arrive + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 60f)) arrive.y = hit.point.y + 0.05f;
            parts.CityArrival = Point("Llegada desde el Parador", arrive);
            parts.CityArrival.rotation = Quaternion.LookRotation(-normal, Vector3.up);

            Debug.Log($"[Litoral] Parador en {Offset}; llegada a la Ciudad en {arrive}");
            return parts;
        }

        /// <summary>
        /// El plato de la ruleta (gira en el juego) y la bolilla, sobre la base de madera de la mesa. La cara y el disco se
        /// guardan como archivos para que se vean también en las capturas del editor.
        /// </summary>
        private static RouletteWheel Wheel(Transform root, Vector3 position, SceneMaterials materials)
        {
            string facePath = ArtFolder + "/Ruleta_Cara.png";
            Texture2D drawn = RouletteWheel.DrawFace(512);
            File.WriteAllBytes(Path.GetFullPath(facePath), drawn.EncodeToPNG());
            Object.DestroyImmediate(drawn);
            AssetDatabase.ImportAsset(facePath);
            var face = AssetDatabase.LoadAssetAtPath<Texture2D>(facePath);

            string meshPath = ArtFolder + "/Ruleta_Plato.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(RouletteWheel.Disc(48), meshPath);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

            Material plateMaterial = materials.Plain("Ruleta_Plato", Color.white, 0.6f);
            plateMaterial.SetTexture("_BaseMap", face);
            plateMaterial.mainTexture = face;
            EditorUtility.SetDirty(plateMaterial);

            var wheel = new GameObject("Ruleta").AddComponent<RouletteWheel>();
            wheel.transform.SetParent(root, true);
            wheel.transform.position = position + Vector3.up * 0.004f;
            var plate = new GameObject("Plato");
            plate.transform.SetParent(wheel.transform, false);
            plate.AddComponent<MeshFilter>().sharedMesh = mesh;
            plate.AddComponent<MeshRenderer>().sharedMaterial = plateMaterial;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Bolilla";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(wheel.transform, false);
            ball.transform.localScale = Vector3.one * 0.032f;
            ball.transform.localPosition = new Vector3(RouletteWheel.PocketRadius * RouletteWheel.Radius, 0.022f, 0f);
            ball.GetComponent<MeshRenderer>().sharedMaterial = materials.Plain("Ruleta_Bolilla", new Color(0.96f, 0.95f, 0.9f), 0.85f);

            var serialized = new SerializedObject(wheel);
            serialized.FindProperty("plate").objectReferenceValue = plate.transform;
            serialized.FindProperty("ball").objectReferenceValue = ball.transform;
            serialized.FindProperty("faceTexture").objectReferenceValue = face;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return wheel;
        }

        private static void Person(Transform root, GameObject prefab, string name, Vector3 position, float yaw, Material clothes)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            person.name = name;
            person.transform.SetParent(root, true);
            person.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (SkinnedMeshRenderer skinned in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
            }
        }

        private static void AddBox(GameObject instance)
        {
            var bounds = new Bounds(instance.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (first) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                first = false;
            }
            var box = new GameObject("Colision").AddComponent<BoxCollider>();
            box.transform.SetParent(instance.transform, false);
            // La caja en los ejes del auto (gira 90°): el tamaño en mundo se pasa a local.
            Vector3 size = instance.transform.InverseTransformVector(bounds.size);
            box.center = box.transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        private static Transform Point(string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.position = position;
            return point;
        }

        private static bool HasMark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return true;
            }
            return false;
        }

        private static Transform Mark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] El Parador no tiene la marca " + name);
        }

        private static Transform NeighborhoodMark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] El barrio no tiene la marca " + name);
        }
    }
}
