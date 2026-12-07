using System.IO;
using Litoral.Client;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Pruebas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// Genera la escena de la prueba H1.1 (movimiento en tercera persona): un patio con grilla,
    /// una pista recta con andamio bajo (pasar agachado), valla (saltar) y tramo para correr,
    /// y a los costados escalones, rampa a una plataforma alta y columnas para probar la cámara.
    /// </summary>
    public static class MovementTestSceneBuilder
    {
        public const string ScenePath = "Assets/Litoral/Scenes/PruebaMovimiento.unity";
        private const string Folder = "Assets/Litoral/Pruebas/Movimiento";

        [MenuItem("Litoral/Generar prueba de movimiento")]
        public static void Build()
        {
            MovementSettings settings = MovementDataBuilder.GetOrCreate();
            GameObject characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterAssetsBuilder.PrefabPath)
                ?? CharacterAssetsBuilder.Build();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorFolders.Ensure(Folder);
            Materials materials = new Materials();

            BuildLighting();
            BuildCourse(materials);

            var runner = new GameObject("Simulacion").AddComponent<SimulationRunner>();
            var keyboard = new GameObject("Controles").AddComponent<KeyboardMouseInput>();

            var bodyObject = new GameObject("Jugador (cuerpo)");
            var body = bodyObject.AddComponent<CharacterController>();
            body.height = settings.StandingHeight;
            body.radius = settings.Radius;
            body.center = new Vector3(0f, settings.StandingHeight * 0.5f + body.skinWidth, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 46f;

            var player = new GameObject("Jugador");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            model.transform.SetParent(player.transform, false);
            var character = player.AddComponent<PlayerCharacter>();
            var animatorDriver = player.AddComponent<CharacterAnimatorDriver>();

            var cameraObject = new GameObject("Camara") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var shoulderCamera = cameraObject.AddComponent<ShoulderCamera>();
            cameraObject.transform.position = new Vector3(0.6f, 2f, -4.2f);

            var hud = new GameObject("Cartel").AddComponent<MovementTestHud>();
            var demo = new GameObject("Demo").AddComponent<MovementDemo>();

            settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementDataBuilder.AssetPath);
            if (settings == null) throw new System.InvalidOperationException("[Litoral] No se pudo cargar " + MovementDataBuilder.AssetPath);
            Wire(character, ("settings", settings), ("runner", runner), ("body", body),
                ("shoulderCamera", shoulderCamera), ("inputSource", keyboard));
            Wire(animatorDriver, ("character", character), ("animator", model.GetComponentInChildren<Animator>()));
            Wire(shoulderCamera, ("target", character), ("viewCamera", camera));
            Wire(hud, ("character", character), ("shoulderCamera", shoulderCamera), ("keyboard", keyboard));
            Wire(demo, ("character", character), ("shoulderCamera", shoulderCamera), ("hud", hud));

            BuildPostProcessing();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + ScenePath);
        }

        private static void Wire(Object target, params (string field, Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(field)
                    ?? throw new System.InvalidOperationException($"[Litoral] {target.GetType().Name} no tiene el campo {field}");
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLighting()
        {
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.92f, 0.82f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.86f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 260f;
        }

        private static void BuildPostProcessing()
        {
            string path = Folder + "/PostProceso.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.3f);
                bloom.threshold.Override(1.1f);
                profile.Add<ColorAdjustments>(true).postExposure.Override(0.2f);
                foreach (VolumeComponent component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }

            var volume = new GameObject("PostProceso").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void BuildCourse(Materials m)
        {
            var root = new GameObject("Pista").transform;

            // Patio con grilla de 1 m (sirve para medir velocidades a ojo).
            Box(root, "Piso", new Vector3(0f, -0.5f, 20f), new Vector3(120f, 1f, 120f), m.Floor);

            // Andamio bajo (1,5 m libres): solo se pasa agachado.
            const float scaffoldHeight = 1.5f;
            foreach (float x in new[] { -2.6f, 2.6f })
            {
                foreach (float z in new[] { 11f, 16f })
                {
                    Box(root, "Andamio (caño)", new Vector3(x, scaffoldHeight * 0.5f, z), new Vector3(0.12f, scaffoldHeight, 0.12f), m.Metal);
                }
            }
            Box(root, "Andamio (tablones)", new Vector3(0f, scaffoldHeight + 0.08f, 13.5f), new Vector3(5.4f, 0.16f, 5.4f), m.Wood);
            Box(root, "Andamio (pared)", new Vector3(-4.5f, 2f, 13.5f), new Vector3(3.6f, 4f, 5.4f), m.Brick);
            Box(root, "Andamio (pared)", new Vector3(4.5f, 2f, 13.5f), new Vector3(3.6f, 4f, 5.4f), m.Brick);

            // Valla baja (0,55 m): se salta.
            Box(root, "Valla", new Vector3(0f, 0.275f, 24.5f), new Vector3(5f, 0.55f, 0.12f), m.Accent);

            // Tramo para correr, con columnas a los costados (la cámara no las atraviesa).
            for (int i = 0; i < 6; i++)
            {
                float z = 30f + i * 3f;
                Box(root, "Columna", new Vector3(-2.4f, 1.75f, z), new Vector3(0.5f, 3.5f, 0.5f), m.Concrete);
                Box(root, "Columna", new Vector3(2.4f, 1.75f, z), new Vector3(0.5f, 3.5f, 0.5f), m.Concrete);
            }

            // Escalones de cajones a la derecha (0,3 m cada uno).
            for (int i = 0; i < 4; i++)
            {
                float height = 0.3f * (i + 1);
                Box(root, "Cajon", new Vector3(8f, height * 0.5f, 4f + i * 0.8f), new Vector3(2f, height, 0.8f), m.Wood);
            }
            Box(root, "Plataforma de cajones", new Vector3(8f, 0.6f, 8.4f), new Vector3(2f, 1.2f, 3.2f), m.Wood);

            // Rampa a una plataforma de 2 m a la izquierda (se puede caer por el borde).
            var ramp = Box(root, "Rampa", new Vector3(-9f, 1f, 6f), new Vector3(3f, 0.2f, 6.4f), m.Concrete);
            ramp.transform.rotation = Quaternion.Euler(-18.2f, 0f, 0f);
            Box(root, "Plataforma alta", new Vector3(-9f, 1f, 11.5f), new Vector3(3f, 2f, 5f), m.Concrete);

            // Pared larga para probar la cámara contra una pared.
            Box(root, "Pared", new Vector3(14f, 2f, 20f), new Vector3(0.4f, 4f, 24f), m.Brick);

            // Contenedores para dar escala.
            Box(root, "Contenedor", new Vector3(-6f, 1.3f, 32f), new Vector3(2.4f, 2.6f, 6f), m.Accent);
            Box(root, "Contenedor", new Vector3(7f, 1.3f, 40f), new Vector3(2.4f, 2.6f, 6f), m.Metal);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            box.isStatic = true;
            return box;
        }

        /// <summary>Materiales simples de la prueba (colores planos y una grilla para el piso).</summary>
        private sealed class Materials
        {
            public readonly Material Floor = Lit("Piso", new Color(0.62f, 0.62f, 0.6f), GridTexture(), 120f);
            public readonly Material Concrete = Lit("Hormigon", new Color(0.7f, 0.69f, 0.66f));
            public readonly Material Brick = Lit("Ladrillo", new Color(0.62f, 0.36f, 0.27f));
            public readonly Material Wood = Lit("Madera", new Color(0.55f, 0.4f, 0.25f));
            public readonly Material Metal = Lit("Metal", new Color(0.36f, 0.42f, 0.48f), smoothness: 0.5f);
            public readonly Material Accent = Lit("Naranja", new Color(0.95f, 0.5f, 0.15f));

            private static Material Lit(string name, Color color, Texture2D texture = null, float tiling = 1f,
                float smoothness = 0.15f)
            {
                string path = $"{Folder}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, path);
                }
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", smoothness);
                if (texture != null)
                {
                    material.SetTexture("_BaseMap", texture);
                    material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                }
                EditorUtility.SetDirty(material);
                return material;
            }

            private static Texture2D GridTexture()
            {
                string path = Folder + "/Grilla.png";
                if (!File.Exists(path))
                {
                    const int size = 256;
                    var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            bool line = x < 3 || y < 3;
                            bool half = x == size / 2 || y == size / 2;
                            float value = line ? 0.55f : half ? 0.85f : 0.95f;
                            texture.SetPixel(x, y, new Color(value, value, value));
                        }
                    }
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                    Object.DestroyImmediate(texture);
                    AssetDatabase.ImportAsset(path);
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
    }
}
