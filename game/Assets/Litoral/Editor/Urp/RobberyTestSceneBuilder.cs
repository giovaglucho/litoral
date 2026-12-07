using System.Collections.Generic;
using System.IO;
using Litoral.Client;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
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
    /// Prueba H1.3 (robo): la esquina de la Ciudad y, en la cuadra que sigue hacia el este, un kiosco
    /// con interior (mostrador, caja, estantes, heladera), panel de alarma en la pared de afuera,
    /// un empleado y un policÃ­a IA que llega desde el fondo de la calle.
    /// En Unity, X = este y Z = norte; la calle de la cuadra va por Z = 0, la vereda norte de Z 4,5 a 7,5.
    /// Uso: Unity -batchmode -executeMethod Litoral.Editor.Urp.RobberyTestSceneBuilder.BuildAndCapture -capturas &lt;carpeta&gt;
    /// </summary>
    public static class RobberyTestSceneBuilder
    {
        public const string ScenePath = "Assets/Litoral/Scenes/PruebaRobo.unity";
        private const string Folder = "Assets/Litoral/Pruebas/Robo";
        private const string CityMaterials = OwnArtImporter.CornerFolder + "/Materiales";

        // Kiosco: de X 47 a 53 y de Z 7,5 (lÃ­nea de edificaciÃ³n) a 13,5; piso del local a la altura de la vereda.
        private const float Sidewalk = 0.15f;
        private static readonly Vector3 DoorPoint = new Vector3(50f, Sidewalk, 6.9f);
        private static readonly Vector3 PanelPoint = new Vector3(52.3f, Sidewalk, 6.9f);
        private static readonly Vector3 RegisterPoint = new Vector3(50.6f, Sidewalk, 10.05f);
        private static readonly Vector3 EmployeePoint = new Vector3(49.4f, Sidewalk, 12.0f);
        private static readonly Vector3 PoliceSpawnPoint = new Vector3(96f, 0f, -2f);
        private static readonly Vector3 PlayerSpawn = new Vector3(37f, Sidewalk, 6f);

        [MenuItem("Litoral/Generar prueba de robo")]
        public static void Build()
        {
            ProjectConfigurator.ConfigureUrp();
            MovementSettings movement = MovementDataBuilder.GetOrCreate();
            RobberySettings robbery = RobberyDataBuilder.GetOrCreate();
            GameObject cornerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.CornerPrefabPath)
                ?? OwnArtImporter.ImportCorner();
            GameObject carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.CarPrefabPath)
                ?? OwnArtImporter.ImportCar();
            GameObject characterPrefab = CharacterAssetsBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Crear la escena descarga los assets sin usar: los datos se cargan de nuevo después.
            movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementDataBuilder.AssetPath);
            robbery = AssetDatabase.LoadAssetAtPath<RobberySettings>(RobberyDataBuilder.AssetPath);
            if (movement == null || robbery == null) throw new System.InvalidOperationException("[Litoral] Faltan los datos de movimiento o del golpe");

            EditorFolders.Ensure(Folder);
            var materials = new Tiles();

            BuildLighting();
            new GameObject("Selector de escenas").AddComponent<SceneRouter>();
            PrefabUtility.InstantiatePrefab(cornerPrefab);
            var car = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            car.transform.SetPositionAndRotation(new Vector3(58.5f, 0f, 3.4f), Quaternion.Euler(0f, 90f, 0f));
            BuildBlock(materials);
            KioskParts kiosk = BuildKiosk(materials);

            // SimulaciÃ³n, controles y jugador (igual que en la prueba de movimiento)
            var runner = new GameObject("Simulacion").AddComponent<SimulationRunner>();
            var keyboard = new GameObject("Controles").AddComponent<KeyboardMouseInput>();
            CharacterController body = NewBody("Jugador (cuerpo)", movement);
            var player = new GameObject("Jugador");
            player.transform.SetPositionAndRotation(PlayerSpawn, Quaternion.Euler(0f, 90f, 0f));
            body.transform.position = PlayerSpawn;
            var playerModel = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            playerModel.transform.SetParent(player.transform, false);
            var character = player.AddComponent<PlayerCharacter>();
            var playerDriver = player.AddComponent<CharacterAnimatorDriver>();
            var playerHands = player.AddComponent<HandsUpPose>();

            var cameraObject = new GameObject("Camara") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var shoulderCamera = cameraObject.AddComponent<ShoulderCamera>();
            shoulderCamera.Yaw = 90f;
            cameraObject.transform.position = PlayerSpawn + new Vector3(-4f, 2f, 0.6f);

            Wire(character, ("settings", movement), ("runner", runner), ("body", body),
                ("shoulderCamera", shoulderCamera), ("inputSource", keyboard));
            Wire(playerDriver, ("character", character), ("animator", playerModel.GetComponentInChildren<Animator>()));
            Wire(playerHands, ("animator", playerModel.GetComponentInChildren<Animator>()));
            Wire(shoulderCamera, ("target", character), ("viewCamera", camera));

            // Empleado detrÃ¡s del mostrador
            var employee = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            employee.name = "Empleado";
            employee.transform.SetPositionAndRotation(EmployeePoint, Quaternion.Euler(0f, 180f, 0f));
            Dress(employee, materials.Tinted("Ropa_Empleado", new Color(1.25f, 0.85f, 0.62f)));
            var employeeHands = employee.AddComponent<HandsUpPose>();
            Wire(employeeHands, ("animator", employee.GetComponentInChildren<Animator>()));

            // PolicÃ­a IA (aparece cuando llega)
            CharacterController officerBody = NewBody("Policia (cuerpo)", movement);
            var officer = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            officer.name = "Policia";
            officer.transform.position = PoliceSpawnPoint;
            Dress(officer, materials.Tinted("Ropa_Policia", new Color(0.55f, 0.72f, 1.35f)));
            var officerNpc = officer.AddComponent<NpcCharacter>();
            var officerDriver = officer.AddComponent<CharacterAnimatorDriver>();
            Wire(officerNpc, ("runner", runner));
            Wire(officerDriver, ("character", officerNpc), ("animator", officer.GetComponentInChildren<Animator>()));

            // Sonidos
            AudioSource alarm = Sound("Timbre de alarma", kiosk.PanelLamp.transform, true, 3f, 70f);
            AudioSource siren = Sound("Sirena", null, true, 10f, 160f);
            AudioSource click = Sound("Clic", null, false, 1f, 10f);
            click.spatialBlend = 0f;

            var controller = new GameObject("Golpe").AddComponent<RobberyController>();
            Wire(controller, ("runner", runner), ("player", character), ("keyboard", keyboard), ("settings", robbery),
                ("movementSettings", movement), ("site", kiosk.Site), ("officer", officerNpc), ("officerBody", officerBody),
                ("employeeHands", employeeHands), ("playerHands", playerHands), ("panelLamp", kiosk.PanelLamp),
                ("panelLight", kiosk.PanelLight), ("registerDrawer", kiosk.Drawer), ("alarmSource", alarm),
                ("sirenSource", siren), ("clickSource", click));
            var hud = new GameObject("Pantalla").AddComponent<RobberyHud>();
            Wire(hud, ("controller", controller), ("player", character), ("keyboard", keyboard));
            var demo = new GameObject("Demo").AddComponent<RobberyDemo>();
            Wire(demo, ("character", character), ("shoulderCamera", shoulderCamera), ("controller", controller), ("hud", hud));

            BuildPostProcessing();
            DynamicGI.UpdateEnvironment();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);
            }
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + ScenePath);
        }

        /// <summary>Escenas del juego: la primera es la que abre (el barrio de prueba); F1-F4 cambian entre ellas.</summary>
        public static void SetBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in new[] { NeighborhoodSceneBuilder.ScenePath, ScenePath, ArtTestSceneBuilder.ScenePath, MovementTestSceneBuilder.ScenePath })
            {
                if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void BuildAndCapture()
        {
            Build();
            string folder = GetArgument("-capturas") ?? "../builds/robo";
            Capture(folder);
        }

        private static void Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
            Camera camera = Camera.main;
            camera.GetComponent<ShoulderCamera>().enabled = false;
            foreach (Animator animator in Object.FindObjectsByType<Animator>())
            {
                animator.Rebind();
                animator.Update(0f);
                for (int i = 0; i < 20; i++) animator.Update(0.05f);
            }
            // El editor deforma la malla una sola vez: la pose del empleado se fija antes de la primera captura.
            RaiseHands(GameObject.Find("Empleado").GetComponentInChildren<Animator>());
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            (string name, Vector3 position, Vector3 look)[] views =
            {
                ("01-la-cuadra", new Vector3(34f, 1.7f, 5.5f), new Vector3(52f, 2f, 9f)),
                ("02-frente-del-kiosco", new Vector3(50.5f, 1.6f, 1.5f), new Vector3(50.5f, 1.8f, 9f)),
                ("03-panel-de-alarma", new Vector3(51.2f, 1.6f, 5.6f), new Vector3(52.3f, 1.5f, 7.5f)),
                ("04-adentro", new Vector3(50.2f, 1.65f, 8.1f), new Vector3(49.8f, 1.2f, 12.5f)),
                ("05-manos-arriba", new Vector3(49.6f, 1.55f, 9.6f), new Vector3(49.4f, 1.45f, 12f)),
                ("06-policia", new Vector3(94.6f, 1.6f, -0.2f), new Vector3(96f, 1.1f, -2f)),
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
            Debug.Log("[Litoral] Capturas del robo en " + Path.GetFullPath(folder));
        }

        private static void RaiseHands(Animator animator)
        {
            animator.SetLayerWeight(animator.GetLayerIndex("Brazos"), 1f);
            for (int i = 0; i < 10; i++) animator.Update(0.05f);
        }

        // ------------------------------------------------------------------ escena

        private sealed class KioskParts
        {
            public KioskSite Site;
            public Renderer PanelLamp;
            public Light PanelLight;
            public Transform Drawer;
        }

        /// <summary>La cuadra al este de la esquina: calle, veredas y frentes de los vecinos.</summary>
        private static void BuildBlock(Tiles m)
        {
            Transform root = new GameObject("Cuadra").transform;
            Floor(root, "Calle", new Vector3(42f, -0.5f, -4.5f), new Vector3(110f, 0f, 4.5f), "Ciudad_Asfalto", 4f);
            Floor(root, "Vereda norte", new Vector3(42f, -0.5f, 4.5f), new Vector3(110f, Sidewalk, 7.5f), "Ciudad_Baldosa", 1.2f);
            Floor(root, "Vereda sur", new Vector3(42f, -0.5f, -7.5f), new Vector3(110f, Sidewalk, -4.5f), "Ciudad_Baldosa", 1.2f);

            (float x0, float x1, float h, string mat)[] north =
            {
                (42f, 47f, 7.2f, "Ciudad_Revoque_Ocre"), (53f, 61f, 10f, "Ciudad_Revoque_Gris"),
                (61f, 72f, 6f, "Ciudad_Ladrillo"), (72f, 84f, 8.5f, "Ciudad_Revoque_Celeste"),
                (84f, 100f, 5.5f, "Ciudad_Revoque_Crema"),
            };
            foreach (var b in north) Building(root, m, b.x0, b.x1, 7.5f, 19.5f, b.h, b.mat, south: true);
            (float x0, float x1, float h, string mat)[] south =
            {
                (42f, 55f, 9f, "Ciudad_Revoque_Rosa"), (55f, 66f, 5f, "Ciudad_Ladrillo"),
                (66f, 80f, 7f, "Ciudad_Revoque_Blanco"), (80f, 100f, 6f, "Ciudad_Revoque_Verde"),
            };
            foreach (var b in south) Building(root, m, b.x0, b.x1, -19.5f, -7.5f, b.h, b.mat, south: false);
            Building(root, m, 100f, 110f, -19.5f, 19.5f, 8f, "Ciudad_Revoque_Gris", south: false);
        }

        private static void Building(Transform root, Tiles m, float x0, float x1, float z0, float z1, float height,
            string material, bool south)
        {
            var center = new Vector3((x0 + x1) / 2f, height / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, height, z1 - z0);
            Box(root, "Edificio", center, size, m.Get(material, Meters(material), size.x, size.y));
            // Ventanas sobre el frente que da a la calle
            float face = south ? z0 - 0.03f : z1 + 0.03f;
            for (float y = 1.2f; y + 1.6f < height; y += 3f)
            {
                for (float x = x0 + 1.6f; x + 1.2f < x1; x += 2.8f)
                {
                    bool door = y < 2f && Mathf.Abs(x - (x0 + x1) / 2f) < 1.5f;
                    Box(root, door ? "Puerta" : "Ventana", new Vector3(x + 0.6f, door ? 1.2f : y + 0.8f, face),
                        new Vector3(1.2f, door ? 2.4f : 1.5f, 0.06f), m.Get(door ? "Ciudad_Madera_Marron" : "Ciudad_Vidriera", 1f, 1.2f, 2.4f));
                }
            }
        }

        private static KioskParts BuildKiosk(Tiles m)
        {
            Transform root = new GameObject("Kiosco").transform;
            Material wall = m.Get("Ciudad_Revoque_Blanco", 3f, 6f, 3.6f);
            const float top = 3.6f;
            // Piso, techo y paredes (frente con vidriera a la izquierda de la puerta)
            Floor(root, "Piso del kiosco", new Vector3(47f, -0.1f, 7.5f), new Vector3(53f, Sidewalk + 0.01f, 13.5f), "Ciudad_Baldosa", 0.8f);
            Box(root, "Techo", new Vector3(50f, top - 0.1f, 10.5f), new Vector3(6f, 0.2f, 6f), wall);
            Box(root, "Pared fondo", new Vector3(50f, top / 2f, 13.4f), new Vector3(6f, top, 0.2f), wall);
            Box(root, "Pared oeste", new Vector3(47.1f, top / 2f, 10.5f), new Vector3(0.2f, top, 6f), wall);
            Box(root, "Pared este", new Vector3(52.9f, top / 2f, 10.5f), new Vector3(0.2f, top, 6f), wall);
            Box(root, "Frente", new Vector3(47.3f, top / 2f, 7.6f), new Vector3(0.6f, top, 0.2f), wall);
            Box(root, "Frente", new Vector3(48.3f, 0.5f, 7.6f), new Vector3(1.4f, 1f, 0.2f), wall);
            Box(root, "Frente", new Vector3(49.2f, top / 2f, 7.6f), new Vector3(0.4f, top, 0.2f), wall);
            Box(root, "Frente", new Vector3(48.5f, 3f, 7.6f), new Vector3(1.8f, 1.2f, 0.2f), wall);
            Box(root, "Dintel", new Vector3(50f, 3f, 7.6f), new Vector3(1.2f, 1.2f, 0.2f), wall);
            Box(root, "Frente", new Vector3(51.8f, top / 2f, 7.6f), new Vector3(2.4f, top, 0.2f), wall);
            Box(root, "Vidriera", new Vector3(48.3f, 1.7f, 7.6f), new Vector3(1.4f, 1.4f, 0.04f), m.City("Ciudad_Vidrio"));
            Box(root, "Marco de la puerta", new Vector3(49.42f, 1.2f, 7.52f), new Vector3(0.05f, 2.4f, 0.24f), m.City("Ciudad_Aluminio"));
            Box(root, "Marco de la puerta", new Vector3(50.58f, 1.2f, 7.52f), new Vector3(0.05f, 2.4f, 0.24f), m.City("Ciudad_Aluminio"));
            Box(root, "Persiana enrollada", new Vector3(50f, 2.5f, 7.4f), new Vector3(1.3f, 0.2f, 0.2f), m.City("Ciudad_Persiana"));

            // Cartel sobre la puerta
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "Cartel";
            sign.transform.SetParent(root, false);
            sign.transform.position = new Vector3(50f, 3.05f, 7.48f);
            sign.transform.localScale = new Vector3(3.6f, 0.9f, 1f);
            sign.GetComponent<Renderer>().sharedMaterial = m.City("Cartel_Kiosco");
            Object.DestroyImmediate(sign.GetComponent<Collider>());

            // Mostrador, caja y estantes
            Material wood = m.Get("Ciudad_Madera_Marron", 1f, 3.4f, 1f);
            Box(root, "Mostrador", new Vector3(49.9f, 0.6f, 10.9f), new Vector3(3.4f, 0.9f, 0.6f), wood);
            Box(root, "Mostrador (tapa)", new Vector3(49.9f, 1.08f, 10.9f), new Vector3(3.5f, 0.06f, 0.7f), m.City("Ciudad_Hormigon"));
            Box(root, "Mostrador (costado)", new Vector3(48.25f, 0.6f, 11.6f), new Vector3(0.3f, 0.9f, 1.2f), wood);
            Transform register = new GameObject("Caja registradora").transform;
            register.SetParent(root, false);
            register.position = new Vector3(50.6f, 1.11f, 10.9f);
            Box(register, "Cuerpo", new Vector3(0f, 0.16f, 0.05f), new Vector3(0.42f, 0.2f, 0.36f), m.City("Ciudad_Plastico_Negro"));
            Box(register, "Pantalla", new Vector3(0f, 0.34f, 0.12f), new Vector3(0.28f, 0.14f, 0.04f), m.City("Ciudad_Plastico_Blanco"));
            GameObject drawer = Box(register, "Cajon", new Vector3(0f, 0.04f, -0.02f), new Vector3(0.4f, 0.08f, 0.34f), m.City("Ciudad_Metal"));
            drawer.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box(drawer.transform, "Billetes", new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.2f, 0.7f), m.Plain("Billetes", new Color(0.35f, 0.55f, 0.4f)));

            foreach (Transform part in register.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;

            Shelves(root, m, new Vector3(50f, 0f, 13.1f), 4.2f, 0.4f, 0f);
            Shelves(root, m, new Vector3(47.42f, 0f, 9.9f), 2.6f, 0.4f, 270f);
            Box(root, "Heladera", new Vector3(52.45f, 1.0f, 9.2f), new Vector3(0.7f, 1.7f, 1.4f), m.City("Ciudad_Plastico_Blanco"));
            Box(root, "Heladera (puerta)", new Vector3(52.08f, 1.05f, 9.2f), new Vector3(0.04f, 1.4f, 1.2f), m.City("Ciudad_Vidriera"));
            Box(root, "Luz del techo", new Vector3(50f, top - 0.22f, 10.5f), new Vector3(1.6f, 0.05f, 0.25f), m.Emissive("Tubo", new Color(1f, 0.97f, 0.9f), 3f));
            var lamp = new GameObject("Luz del local").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.position = new Vector3(50f, 3.1f, 10.5f);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 4f;
            lamp.color = new Color(1f, 0.96f, 0.88f);
            lamp.shadows = LightShadows.Soft;

            // Panel de alarma en la pared de afuera, a la derecha de la puerta
            Box(root, "Panel de alarma", new Vector3(52.3f, 1.5f, 7.45f), new Vector3(0.34f, 0.44f, 0.1f), m.City("Ciudad_Plastico_Negro"));
            Box(root, "Panel (teclado)", new Vector3(52.3f, 1.43f, 7.395f), new Vector3(0.22f, 0.18f, 0.012f), m.City("Ciudad_Plastico_Blanco"));
            GameObject lampBox = Box(root, "Panel (luz)", new Vector3(52.3f, 1.63f, 7.395f), new Vector3(0.08f, 0.08f, 0.02f),
                m.Emissive("Luz del panel", Color.green, 1f));
            Object.DestroyImmediate(lampBox.GetComponent<Collider>());
            var panelLight = new GameObject("Panel (resplandor)").AddComponent<Light>();
            panelLight.transform.SetParent(root, false);
            panelLight.transform.position = new Vector3(52.3f, 1.64f, 7.25f);
            panelLight.type = LightType.Point;
            panelLight.range = 1.5f;
            panelLight.color = Color.green;
            panelLight.intensity = 0.3f;
            panelLight.shadows = LightShadows.None;

            // Marcas para la simulaciÃ³n
            var site = new GameObject("Marcas del kiosco").AddComponent<KioskSite>();
            site.transform.SetParent(root, false);
            site.Door = Mark(site.transform, "Puerta (afuera)", DoorPoint);
            site.InsideMin = Mark(site.transform, "Interior (min)", new Vector3(47.2f, Sidewalk, 7.7f));
            site.InsideMax = Mark(site.transform, "Interior (max)", new Vector3(52.8f, top, 13.3f));
            site.Panel = Mark(site.transform, "Panel (donde pararse)", PanelPoint);
            site.Register = Mark(site.transform, "Caja (donde pararse)", RegisterPoint);
            site.Employee = Mark(site.transform, "Lugar del empleado", EmployeePoint);
            site.PoliceSpawn = Mark(site.transform, "Llegada del policÃ­a", PoliceSpawnPoint);

            return new KioskParts
            {
                Site = site,
                PanelLamp = lampBox.GetComponent<Renderer>(),
                PanelLight = panelLight,
                Drawer = drawer.transform,
            };
        }

        private static void Shelves(Transform root, Tiles m, Vector3 basePoint, float width, float depth, float yaw)
        {
            var unit = new GameObject("Estante").transform;
            unit.SetParent(root, false);
            unit.SetPositionAndRotation(basePoint, Quaternion.Euler(0f, yaw, 0f));
            Material wood = m.Get("Ciudad_Madera_Blanca", 1f, width, 2.2f);
            Box(unit, "Fondo", new Vector3(0f, 1.25f, 0.18f), new Vector3(width, 2.2f, 0.04f), wood);
            Color[] colors =
            {
                new Color(0.8f, 0.15f, 0.1f), new Color(0.95f, 0.75f, 0.1f), new Color(0.1f, 0.35f, 0.7f),
                new Color(0.15f, 0.55f, 0.2f), new Color(0.9f, 0.45f, 0.1f), new Color(0.55f, 0.2f, 0.5f),
                new Color(0.9f, 0.9f, 0.85f),
            };
            var random = new System.Random(7 + (int)yaw);
            for (int level = 0; level < 4; level++)
            {
                float y = 0.35f + level * 0.5f;
                Box(unit, "Tabla", new Vector3(0f, y, 0f), new Vector3(width, 0.03f, depth), wood);
                for (float x = -width / 2f + 0.12f; x < width / 2f - 0.12f;)
                {
                    float w = 0.08f + (float)random.NextDouble() * 0.14f;
                    float h = 0.12f + (float)random.NextDouble() * 0.22f;
                    Material product = m.Plain("Producto " + random.Next(colors.Length), colors[random.Next(colors.Length)]);
                    GameObject item = Box(unit, "Producto", new Vector3(x + w / 2f, y + 0.015f + h / 2f, -0.02f),
                        new Vector3(w * 0.9f, h, depth * 0.7f), product);
                    Object.DestroyImmediate(item.GetComponent<Collider>());
                    x += w + 0.01f;
                }
            }
        }

        private static float Meters(string material)
        {
            if (material.Contains("Ladrillo")) return 1.04f;
            if (material.Contains("Revoque")) return 3f;
            return 1f;
        }

        // ------------------------------------------------------------------ piezas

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

        /// <summary>Cambia la ropa por una versiÃ³n teÃ±ida (empleado, policÃ­a).</summary>
        private static void Dress(GameObject model, Material clothes)
        {
            foreach (SkinnedMeshRenderer skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
            }
        }

        private static AudioSource Sound(string name, Transform parent, bool loop, float min, float max)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            if (parent != null) source.transform.SetParent(parent, false);
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = min;
            source.maxDistance = max;
            return source;
        }

        private static Transform Mark(Transform parent, string name, Vector3 position)
        {
            var mark = new GameObject(name).transform;
            mark.SetParent(parent, false);
            mark.position = position;
            return mark;
        }

        private static void Floor(Transform root, string name, Vector3 min, Vector3 max, string material, float meters)
        {
            var size = max - min;
            var box = Box(root, name, (min + max) / 2f, size, null);
            box.GetComponent<Renderer>().sharedMaterial = Tiles.Current.Get(material, meters, size.x, size.z);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
            box.isStatic = true;
            return box;
        }

        /// <summary>
        /// Materiales de la ciudad repetidos a escala: las texturas son de N metros y un cubo de Unity
        /// estira la textura entera en cada cara, asÃ­ que se hace una copia del material por tamaÃ±o.
        /// </summary>
        private sealed class Tiles
        {
            public static Tiles Current;
            private readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

            public Tiles()
            {
                Current = this;
                EditorFolders.Ensure(Folder + "/Materiales");
            }

            public Material City(string name)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{CityMaterials}/{name}.mat");
                if (material == null) throw new FileNotFoundException("[Litoral] Falta el material " + name);
                return material;
            }

            public Material Get(string name, float meters, float width, float height)
            {
                Vector2 tiling = new Vector2(Mathf.Max(1f, Mathf.Round(width / meters * 2f) / 2f),
                    Mathf.Max(1f, Mathf.Round(height / meters * 2f) / 2f));
                string key = $"{name}_{tiling.x:0.#}x{tiling.y:0.#}";
                if (cache.TryGetValue(key, out Material cached)) return cached;
                string path = $"{Folder}/Materiales/{key}.mat";
                AssetDatabase.DeleteAsset(path);
                var material = new Material(City(name));
                material.SetTextureScale("_BaseMap", tiling);
                AssetDatabase.CreateAsset(material, path);
                cache[key] = material;
                return material;
            }

            public Material Plain(string name, Color color)
            {
                if (cache.TryGetValue(name, out Material cached)) return cached;
                string path = $"{Folder}/Materiales/{name}.mat";
                AssetDatabase.DeleteAsset(path);
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.35f);
                AssetDatabase.CreateAsset(material, path);
                cache[name] = material;
                return material;
            }

            public Material Emissive(string name, Color color, float intensity)
            {
                Material material = Plain(name, color);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", color * intensity);
                EditorUtility.SetDirty(material);
                return material;
            }

            /// <summary>La ropa del personaje teÃ±ida de otro color.</summary>
            public Material Tinted(string name, Color tint)
            {
                string path = $"{Folder}/Materiales/{name}.mat";
                AssetDatabase.DeleteAsset(path);
                var source = AssetDatabase.LoadAssetAtPath<Material>(OwnArtImporter.CharacterFolder + "/Materiales/Personaje_Ropa.mat");
                var material = new Material(source);
                material.SetColor("_BaseColor", tint);
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
        }

        // ------------------------------------------------------------------ comunes

        private static void BuildLighting()
        {
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.78f, 0.84f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 220f;
        }

        private static void BuildPostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Litoral/Pruebas/Arte/PostProceso.asset");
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
