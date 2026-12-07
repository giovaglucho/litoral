using Litoral.Client.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Litoral.Editor.Urp.Pruebas
{
    /// <summary>
    /// Prueba H1.2 (descartable): la costanera de H1.1 con un personaje en tercera persona,
    /// cámara al hombro y obstáculos para correr, saltar y agacharse.
    /// Uso: Unity -batchmode -quit -projectPath game -executeMethod Litoral.Editor.Urp.Pruebas.MovementTestBuilder.Build
    /// </summary>
    public static class MovementTestBuilder
    {
        public const string ScenePath = CostaneraBuilder.Folder + "/Movimiento.unity";
        public const string SettingsPath = "Assets/Data/Movimiento/MovimientoAPie.asset";

        private const int PlayerLayer = 2; // "Ignore Raycast": la cámara y los chequeos no chocan con el propio personaje.
        private static readonly Vector3 Spawn = new Vector3(-205f, 0.2f, 10.5f);

        [MenuItem("Litoral/Pruebas/Generar prueba de movimiento (H1.2)")]
        public static void Build()
        {
            CostaneraBuilder.Build();
            Scene scene = EditorSceneManager.OpenScene(CostaneraBuilder.ScenePath, OpenSceneMode.Single);
            Object.DestroyImmediate(GameObject.Find("Main Camera"));

            CreateObstacles();
            MovementSettings settings = LoadOrCreateSettings();
            var cameraObject = CreateCamera();
            var player = CreatePlayer(settings, cameraObject.transform);
            cameraObject.GetComponent<ShoulderCamera>().Configure(player);
            cameraObject.AddComponent<MovementHud>().Configure(player);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(CostaneraBuilder.ScenePath, true),
                new EditorBuildSettingsScene(SceneBuilder.BootScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Prueba de movimiento generada: " + ScenePath);
        }

        /// <summary>El asset de datos se crea una sola vez; si ya existe se respetan sus valores.</summary>
        private static MovementSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            if (settings != null) return settings;

            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/Movimiento")) AssetDatabase.CreateFolder("Assets/Data", "Movimiento");
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            settings.WalkSpeed = 2.4f;
            settings.RunSpeed = 6.2f;
            settings.CrouchSpeed = 1.5f;
            settings.GroundAcceleration = 28f;
            settings.AirControl = 0.3f;
            settings.JumpSpeed = 5.4f;
            settings.Gravity = 18f;
            settings.GroundStickSpeed = 2f;
            settings.StandingHeight = 1.8f;
            settings.CrouchingHeight = 1.1f;
            AssetDatabase.CreateAsset(settings, SettingsPath);
            return settings;
        }

        private static void CreateObstacles()
        {
            var wood = LoadMaterial("Madera");
            var metal = LoadMaterial("Metal");
            var concrete = LoadMaterial("Hormigon");
            Transform root = new GameObject("Obstaculos de prueba").transform;
            const float floor = 0.15f; // altura del paseo

            // Cajones en escalera: 0,6 m se sube saltando; 1,2 y 1,8 m, de a uno.
            for (int i = 0; i < 3; i++)
            {
                float height = 0.6f * (i + 1);
                CostaneraBuilder.MeshBox("Cajon", root, new Vector3(-196f + i * 1.2f, floor, 12.2f), new Vector3(1.2f, height, 1.2f), new Vector2(1.2f, 1.2f), wood);
            }

            // Andamio bajo: techo a 1,4 m que obliga a agacharse para pasar por el paseo.
            const float tunnelX = -186f, tunnelLength = 5f, gap = 1.4f;
            CostaneraBuilder.MeshBox("Andamio techo", root, new Vector3(tunnelX, floor + gap, 10.5f), new Vector3(tunnelLength, 0.25f, 7f), new Vector2(2f, 2f), wood);
            foreach (float dx in new[] { -tunnelLength * 0.5f, tunnelLength * 0.5f })
            foreach (float z in new[] { 7.15f, 13.5f })
            {
                CostaneraBuilder.Primitive(PrimitiveType.Cube, "Andamio pata", root, new Vector3(tunnelX + dx, floor + gap * 0.5f, z), new Vector3(0.12f, gap, 0.12f), metal);
            }

            // Rampa de 8 m a 20°: su punta alta queda al ras de la plataforma (2,2 m).
            var ramp = CostaneraBuilder.MeshBox("Rampa", root, new Vector3(-176.1f, 0.455f, 11f), new Vector3(8f, 0.4f, 3f), new Vector2(2f, 2f), concrete);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, 20f);
            CostaneraBuilder.MeshBox("Plataforma", root, new Vector3(-170.5f, floor, 11f), new Vector3(4f, 2.05f, 3f), new Vector2(2f, 2f), concrete);

            // Vallas bajas para saltar corriendo.
            for (int i = 0; i < 3; i++)
            {
                CostaneraBuilder.MeshBox("Valla", root, new Vector3(-160f + i * 6f, floor, 10.5f), new Vector3(0.15f, 0.55f, 3f), new Vector2(1f, 1f), metal);
            }
        }

        private static GameObject CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2000f;
            camera.fieldOfView = 60f;
            cameraObject.AddComponent<AudioListener>();
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cameraObject.AddComponent<ShoulderCamera>();
            cameraObject.transform.position = Spawn + new Vector3(-3f, 2f, 0f);
            return cameraObject;
        }

        private static ThirdPersonController CreatePlayer(MovementSettings settings, Transform cameraTransform)
        {
            var player = new GameObject("Jugador");
            player.transform.SetPositionAndRotation(Spawn, Quaternion.Euler(0f, 90f, 0f)); // mirando hacia el este, por el paseo

            var controller = player.AddComponent<CharacterController>();
            controller.height = settings.StandingHeight;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, settings.StandingHeight * 0.5f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.04f;

            var rig = BuildMannequin(player.transform, out float legLength);
            var thirdPerson = player.AddComponent<ThirdPersonController>();
            thirdPerson.Configure(settings, cameraTransform, rig);
            SetLayerRecursively(player, PlayerLayer);
            return thirdPerson;
        }

        /// <summary>Muñeco estilizado: piernas, torso con capucha, cabeza y brazos con pivotes para animar.</summary>
        private static CharacterRig BuildMannequin(Transform parent, out float legLength)
        {
            var hoodie = PlayerMaterial("Jugador buzo", new Color(0.16f, 0.36f, 0.42f));
            var pants = PlayerMaterial("Jugador pantalon", new Color(0.16f, 0.18f, 0.26f));
            var skin = PlayerMaterial("Jugador piel", new Color(0.86f, 0.66f, 0.52f));
            var shoes = PlayerMaterial("Jugador zapatillas", new Color(0.92f, 0.92f, 0.9f));
            legLength = 0.88f;

            Transform model = Pivot("Modelo", parent, Vector3.zero);
            Transform hips = Pivot("Cadera", model, new Vector3(0f, legLength, 0f));
            Part(PrimitiveType.Cube, "Pelvis", hips, new Vector3(0f, 0.04f, 0f), new Vector3(0.42f, 0.2f, 0.24f), pants);

            Transform leftLeg = Pivot("Pierna izquierda", hips, new Vector3(-0.11f, 0f, 0f));
            Transform rightLeg = Pivot("Pierna derecha", hips, new Vector3(0.11f, 0f, 0f));
            foreach (Transform leg in new[] { leftLeg, rightLeg })
            {
                Part(PrimitiveType.Cube, "Pierna", leg, new Vector3(0f, -legLength * 0.5f + 0.04f, 0f), new Vector3(0.17f, legLength - 0.08f, 0.19f), pants);
                Part(PrimitiveType.Cube, "Zapatilla", leg, new Vector3(0f, -legLength + 0.05f, 0.05f), new Vector3(0.18f, 0.1f, 0.3f), shoes);
            }

            Transform torso = Pivot("Torso", hips, new Vector3(0f, 0.1f, 0f));
            Part(PrimitiveType.Cube, "Buzo", torso, new Vector3(0f, 0.3f, 0f), new Vector3(0.48f, 0.6f, 0.27f), hoodie);
            Part(PrimitiveType.Sphere, "Capucha", torso, new Vector3(0f, 0.62f, -0.1f), new Vector3(0.36f, 0.26f, 0.22f), hoodie);
            Part(PrimitiveType.Sphere, "Cabeza", torso, new Vector3(0f, 0.8f, 0.01f), new Vector3(0.27f, 0.3f, 0.28f), skin);

            Transform leftArm = Pivot("Brazo izquierdo", torso, new Vector3(-0.31f, 0.56f, 0f));
            Transform rightArm = Pivot("Brazo derecho", torso, new Vector3(0.31f, 0.56f, 0f));
            foreach (Transform arm in new[] { leftArm, rightArm })
            {
                Part(PrimitiveType.Cube, "Brazo", arm, new Vector3(0f, -0.27f, 0f), new Vector3(0.13f, 0.52f, 0.15f), hoodie);
                Part(PrimitiveType.Cube, "Mano", arm, new Vector3(0f, -0.57f, 0f), new Vector3(0.1f, 0.1f, 0.1f), skin);
            }

            var rig = model.gameObject.AddComponent<CharacterRig>();
            rig.Configure(hips, torso, leftArm, rightArm, leftLeg, rightLeg, legLength);
            return rig;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material LoadMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{CostaneraBuilder.Folder}/Materiales/{name}.mat");

        private static Material PlayerMaterial(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, $"{CostaneraBuilder.Folder}/Materiales/{name}.mat");
            return material;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
