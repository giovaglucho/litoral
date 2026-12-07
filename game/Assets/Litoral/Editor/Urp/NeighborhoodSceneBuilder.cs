using System.IO;
using Litoral.Client;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Roles;
using Litoral.Client.Robo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H2.1: escena "Barrio" con el barrio de prueba (tools/blender/barrio.py), el río y el Puente como Paso de salida.
    /// El jugador aparece sobre el Puente, del lado del Cordón, mirando a la Ciudad.
    /// En Unity, X = este y Z = norte. Los puntos del juego salen de las marcas "Marca_" del modelo.
    /// Uso: Unity -batchmode -executeMethod Litoral.Editor.Urp.NeighborhoodSceneBuilder.BuildAndCapture -capturas &lt;carpeta&gt;
    /// </summary>
    public static class NeighborhoodSceneBuilder
    {
        public const string ScenePath = "Assets/Litoral/Scenes/Barrio.unity";
        private const string Folder = "Assets/Litoral/Pruebas/Barrio";
        private const float WaterLevel = -9.2f;

        [MenuItem("Litoral/Generar barrio de prueba")]
        public static void Build()
        {
            ProjectConfigurator.ConfigureUrp();
            MovementDataBuilder.GetOrCreate();
            RoleDataBuilder.GetOrCreate();
            OwnArtImporter.ImportNeighborhood();
            GameObject characterPrefab = CharacterAssetsBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Crear la escena descarga los assets sin usar: se cargan de nuevo después.
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementDataBuilder.AssetPath);
            var roleSettings = AssetDatabase.LoadAssetAtPath<RoleSettings>(RoleDataBuilder.AssetPath);
            var neighborhoodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.NeighborhoodPrefabPath);
            characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(characterPrefab));
            if (movement == null || neighborhoodPrefab == null) throw new System.InvalidOperationException("[Litoral] Faltan datos o el barrio");
            EditorFolders.Ensure(Folder);

            BuildLighting();
            new GameObject("Selector de escenas").AddComponent<SceneRouter>();
            var neighborhood = (GameObject)PrefabUtility.InstantiatePrefab(neighborhoodPrefab);
            BuildWater();

            Transform entry = Mark(neighborhood, "Entrada");
            var runner = new GameObject("Simulacion").AddComponent<SimulationRunner>();
            var keyboard = new GameObject("Controles").AddComponent<KeyboardMouseInput>();
            CharacterController body = NewBody("Jugador (cuerpo)", movement);
            var player = new GameObject("Jugador");
            player.transform.SetPositionAndRotation(entry.position, Quaternion.Euler(0f, 270f, 0f));
            body.transform.position = entry.position;
            var playerModel = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            playerModel.transform.SetParent(player.transform, false);
            var character = player.AddComponent<PlayerCharacter>();
            var driver = player.AddComponent<CharacterAnimatorDriver>();

            var cameraObject = new GameObject("Camara") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2500f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var shoulderCamera = cameraObject.AddComponent<ShoulderCamera>();
            shoulderCamera.Yaw = 270f;
            cameraObject.transform.position = entry.position + new Vector3(4f, 2f, 0.6f);

            Wire(character, ("settings", movement), ("runner", runner), ("body", body),
                ("shoulderCamera", shoulderCamera), ("inputSource", keyboard));
            Wire(driver, ("character", character), ("animator", playerModel.GetComponentInChildren<Animator>()));
            Wire(shoulderCamera, ("target", character), ("viewCamera", camera));

            var monitor = new GameObject("Paso de salida").AddComponent<PassMonitor>();
            Wire(monitor, ("player", character), ("lineStart", Mark(neighborhood, "Paso_A")),
                ("lineEnd", Mark(neighborhood, "Paso_B")), ("outsidePoint", Mark(neighborhood, "Paso_Afuera")));
            var balaclava = playerModel.AddComponent<BalaclavaView>();
            var roles = player.AddComponent<PlayerRoleController>();
            Wire(roles, ("player", character), ("monitor", monitor), ("settings", roleSettings),
                ("balaclava", balaclava), ("keyboard", keyboard));
            var hud = new GameObject("Pantalla").AddComponent<NeighborhoodHud>();
            Wire(hud, ("monitor", monitor), ("roles", roles), ("keyboard", keyboard));
            var demo = new GameObject("Demo de roles").AddComponent<RolesDemo>();
            Wire(demo, ("character", character), ("shoulderCamera", shoulderCamera), ("roles", roles));

            BuildPostProcessing();
            DynamicGI.UpdateEnvironment();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);
            }
            RobberyTestSceneBuilder.SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + ScenePath);
        }

        public static void BuildAndCapture()
        {
            Build();
            Capture(GetArgument("-capturas") ?? "../builds/barrio");
        }

        private static void Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
            Camera camera = Camera.main;
            camera.GetComponent<ShoulderCamera>().enabled = false;
            GameObject neighborhood = GameObject.Find("Barrio");
            Vector3 kiosk = Mark(neighborhood, "Comercio_1_Kiosco").position;
            Vector3 bank = Mark(neighborhood, "Banco").position;
            Vector3 police = Mark(neighborhood, "Comisaria").position;
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            (string name, Vector3 position, Vector3 look)[] views =
            {
                ("01-llegando-por-el-puente", new Vector3(785f, 9.6f, 403f), new Vector3(380f, 4f, 330f)),
                ("02-el-paso", new Vector3(600f, 8.9f, 405f), new Vector3(560f, 9f, 401f)),
                ("03-la-avenida", new Vector3(371f, 1.7f, 380f), new Vector3(371f, 4f, 200f)),
                ("04-la-peatonal", new Vector3(28f, 1.7f, 187.5f), new Vector3(200f, 3f, 187.5f)),
                ("05-el-kiosco", kiosk + new Vector3(-8f, 1.7f, 11f), kiosk + new Vector3(0f, 2.5f, -3f)),
                ("06-el-banco", bank + new Vector3(-14f, 1.7f, -8f), bank + new Vector3(0f, 6f, 6f)),
                ("07-la-comisaria", police + new Vector3(12f, 1.7f, -9f), police + new Vector3(0f, 4f, 5f)),
                ("08-el-monumento", new Vector3(395f, 1.7f, 140f), new Vector3(410f, 16f, 187.5f)),
                ("09-la-barranca", new Vector3(452f, -6.3f, 120f), new Vector3(440f, -1f, 190f)),
                ("10-de-arriba", new Vector3(-120f, 230f, -150f), new Vector3(220f, 0f, 210f)),
            };
            foreach ((string name, Vector3 position, Vector3 look) in views)
            {
                camera.transform.position = position;
                camera.transform.LookAt(look);
                camera.Render();
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(image);
            texture.Release();
            Debug.Log("[Litoral] Capturas del barrio en " + Path.GetFullPath(folder));
        }

        // ------------------------------------------------------------------ piezas

        private static Transform Mark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] El barrio no tiene la marca " + name);
        }

        /// <summary>El río: un plano marrón y brillante que llega hasta la otra orilla.</summary>
        private static void BuildWater()
        {
            string path = Folder + "/Agua.mat";
            AssetDatabase.DeleteAsset(path);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.33f, 0.25f, 0.16f));
            material.SetFloat("_Smoothness", 0.86f);
            AssetDatabase.CreateAsset(material, path);
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Rio";
            water.transform.position = new Vector3(1500f, WaterLevel, 200f);
            water.transform.localScale = new Vector3(210f, 1f, 300f);
            water.GetComponent<Renderer>().sharedMaterial = material;
            water.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.isStatic = true;
        }

        private static CharacterController NewBody(string name, MovementSettings settings)
        {
            var body = new GameObject(name).AddComponent<CharacterController>();
            body.height = settings.StandingHeight;
            body.radius = settings.Radius;
            body.center = new Vector3(0f, settings.StandingHeight * 0.5f + body.skinWidth, 0f);
            body.stepOffset = 0.35f;
            body.slopeLimit = 46f;
            return body;
        }

        private static void BuildLighting()
        {
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.88f, 0.74f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, -50f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.78f, 0.8f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 1400f;
        }

        private static void BuildPostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Litoral/Pruebas/Arte/PostProceso.asset");
            if (profile == null) return;
            var volume = new GameObject("PostProceso").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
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

        private static string GetArgument(string name)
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
