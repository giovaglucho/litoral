using System.IO;
using Litoral.Client;
using Litoral.Client.Banking;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Custody;
using Litoral.Client.Characters;
using Litoral.Client.Fame;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Client.Police;
using Litoral.Client.Roles;
using Litoral.Client.Robo;
using Litoral.Client.Trash;
using UnityEditor;
using UnityEditor.SceneManagement;
using Litoral.Client.Interface;
using Litoral.Client.Map;
using Litoral.Client.Options;
using Litoral.Client.Missions;
using Litoral.Client.Parador;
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
            HeistDataBuilder.GetOrCreate();
            FenceDataBuilder.GetOrCreate();
            FameDataBuilder.GetOrCreate();
            PoliceDataBuilder.GetOrCreate();
            CustodyDataBuilder.GetOrCreate();
            BankDataBuilder.GetOrCreate();
            TrashDataBuilder.GetOrCreate();
            ParadorDataBuilder.GetOrCreate();
            OwnArtImporter.ImportNeighborhood();
            OwnArtImporter.ImportParador();
            OwnArtImporter.ImportDumpster();
            GameObject characterPrefab = CharacterAssetsBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Crear la escena descarga los assets sin usar: se cargan de nuevo después.
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementDataBuilder.AssetPath);
            var roleSettings = AssetDatabase.LoadAssetAtPath<RoleSettings>(RoleDataBuilder.AssetPath);
            var heistSettings = AssetDatabase.LoadAssetAtPath<HeistSettings>(HeistDataBuilder.AssetPath);
            var fenceSettings = AssetDatabase.LoadAssetAtPath<FenceSettings>(FenceDataBuilder.AssetPath);
            var fameSettings = AssetDatabase.LoadAssetAtPath<FameSettings>(FameDataBuilder.AssetPath);
            var policeSettings = AssetDatabase.LoadAssetAtPath<PoliceSettings>(PoliceDataBuilder.AssetPath);
            var custodySettings = AssetDatabase.LoadAssetAtPath<CustodySettings>(CustodyDataBuilder.AssetPath);
            var bankSettings = AssetDatabase.LoadAssetAtPath<BankSettings>(BankDataBuilder.AssetPath);
            var trashSettings = AssetDatabase.LoadAssetAtPath<TrashSettings>(TrashDataBuilder.AssetPath);
            var paradorSettings = AssetDatabase.LoadAssetAtPath<ParadorSettings>(ParadorDataBuilder.AssetPath);
            var neighborhoodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.NeighborhoodPrefabPath);
            characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(characterPrefab));
            if (movement == null || neighborhoodPrefab == null || heistSettings == null) throw new System.InvalidOperationException("[Litoral] Faltan datos o el barrio");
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
            camera.nearClipPlane = 0.05f; // la cámara puede quedar pegada a una pared sin cortarla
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
            // H2.5: la fama del ladrón
            var fame = new GameObject("Fama").AddComponent<FameController>();
            Wire(fame, ("runner", runner), ("roles", roles), ("monitor", monitor), ("settings", fameSettings));
            // H2.3: el kiosco con interior y el golpe chico
            var materials = new SceneMaterials(Folder, OwnArtImporter.NeighborhoodFolder + "/Materiales",
                OwnArtImporter.CornerFolder + "/Materiales");
            KioskInteriorBuilder.Parts kiosk = KioskInteriorBuilder.Build(neighborhood, characterPrefab, runner, materials);
            var playerHands = player.AddComponent<HandsUpPose>();
            Wire(playerHands, ("animator", playerModel.GetComponentInChildren<Animator>()));
            // H2.6: la policía IA (patrullas a pie que salen de la comisaría)
            var police = new GameObject("Policia (reglas)").AddComponent<PoliceController>();
            var officers = new NpcCharacter[policeSettings.Officers];
            var officerBodies = new CharacterController[policeSettings.Officers];
            var officersRoot = new GameObject("Policias").transform;
            Material uniform = materials.Tinted("Ropa_Policia", new Color(0.55f, 0.72f, 1.35f));
            for (int i = 0; i < officers.Length; i++)
            {
                officerBodies[i] = NewBody($"Policia {i + 1} (cuerpo)", movement);
                officerBodies[i].transform.SetParent(officersRoot, true);
                var officer = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
                officer.name = $"Policia {i + 1}";
                officer.transform.SetParent(officersRoot, true);
                foreach (SkinnedMeshRenderer skinned in officer.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = uniform;
                }
                officers[i] = officer.AddComponent<NpcCharacter>();
                var officerDriver = officer.AddComponent<CharacterAnimatorDriver>();
                Wire(officers[i], ("runner", runner));
                Wire(officerDriver, ("character", officers[i]), ("animator", officer.GetComponentInChildren<Animator>()));
            }
            var stationDoor = new GameObject("Comisaria (puerta)").transform;
            stationDoor.position = Mark(neighborhood, "Comisaria").position;
            AudioSource alarm = Sound("Timbre de alarma", kiosk.PanelLamp.transform, true, 3f, 80f);
            // MB.3: sirena más suave (el supervisor la encontraba molesta): se oye cerca y se apaga con la distancia.
            AudioSource siren = Sound("Sirena", null, true, 6f, 140f);
            siren.volume = 0.45f;
            siren.dopplerLevel = 0f;
            AudioSource click = Sound("Clic", null, false, 1f, 10f);
            click.spatialBlend = 0f;
            AudioSource crash = Sound("Golpe", null, false, 1f, 10f);
            crash.spatialBlend = 0f;
            var heist = new GameObject("Golpe al kiosco").AddComponent<ShopHeistController>();
            // H2.7: rendición, esposado, parte y reaparición
            var custody = new GameObject("Custodia").AddComponent<CustodyController>();
            Wire(heist, ("monitor", monitor), ("runner", runner), ("player", character), ("keyboard", keyboard), ("roles", roles),
                ("settings", heistSettings), ("movementSettings", movement), ("site", kiosk.Site), ("fame", fame), ("police", police),
                ("panelLamp", kiosk.PanelLamp), ("panelLight", kiosk.PanelLight), ("serviceDoor", kiosk.ServiceDoor),
                ("alarmSource", alarm), ("clickSource", click), ("crashSource", crash));
            WireArray(heist, "employeeHands", kiosk.EmployeeHands);
            WireArray(heist, "customers", kiosk.Customers);
            WireArray(heist, "customerHands", kiosk.CustomerHands);
            Wire(police, ("runner", runner), ("player", character), ("roles", roles), ("monitor", monitor),
                ("fame", fame), ("heist", heist), ("settings", policeSettings), ("movementSettings", movement), ("station", stationDoor),
                ("custody", custody), ("sirenSource", siren));
            Wire(custody, ("runner", runner), ("player", character), ("keyboard", keyboard), ("roles", roles), ("monitor", monitor),
                ("fame", fame), ("heist", heist), ("police", police), ("settings", custodySettings), ("playerHands", playerHands));
            WireArray(police, "officers", officers);
            WireArray(police, "officerBodies", officerBodies);
            var heistHud = new GameObject("Pantalla del golpe").AddComponent<HeistHud>();
            Wire(heistHud, ("heist", heist));

            // H2.4: el reducidor en su furgón, la mochila en grilla y sus ventanas
            FenceSceneBuilder.Parts fenceParts = FenceSceneBuilder.Build(neighborhood, characterPrefab, materials);
            AudioSource fenceClick = Sound("Clic del reducidor", null, false, 1f, 10f);
            fenceClick.spatialBlend = 0f;
            var fence = new GameObject("Reducidor (reglas)").AddComponent<FenceController>();
            Wire(fence, ("runner", runner), ("player", character), ("keyboard", keyboard), ("roles", roles), ("monitor", monitor),
                ("heist", heist), ("fame", fame), ("settings", fenceSettings), ("van", fenceParts.Van), ("counter", fenceParts.Counter),
                ("clickSource", fenceClick));
            WireArray(fence, "spots", fenceParts.Spots);
            WireArray(fence, "cashStacks", fenceParts.CashStacks);
            var fenceHud = new GameObject("Pantalla del reducidor").AddComponent<FenceHud>();
            Wire(fenceHud, ("fence", fence), ("player", character));
            // GDD 3.0: contenedores de basura en la calle, junto al cordón (cualquiera los revisa)
            Transform[] dumpsters = BuildDumpsters();
            AudioSource trashClick = Sound("Clic de la basura", null, false, 1f, 10f);
            trashClick.spatialBlend = 0f;
            var trash = new GameObject("Basura (reglas)").AddComponent<TrashController>();
            Wire(trash, ("runner", runner), ("player", character), ("keyboard", keyboard), ("heist", heist),
                ("settings", trashSettings), ("clickSource", trashClick));
            WireArray(trash, "bins", dumpsters);
            var trashHud = new GameObject("Pantalla de la basura").AddComponent<TrashHud>();
            Wire(trashHud, ("trash", trash));

            var inventory = new GameObject("Ventanas de inventario").AddComponent<InventoryUi>();
            Wire(inventory, ("heist", heist), ("fence", fence), ("keyboard", keyboard), ("trash", trash));

            // H3.1: el Banco Ribereño (interior modelado: ventanillas con empleados y cajeros en el vestíbulo)
            BankSceneBuilder.Parts bankParts = BankSceneBuilder.Build(neighborhood, characterPrefab, materials);
            AudioSource bankClick = Sound("Clic del banco", null, false, 1f, 10f);
            bankClick.spatialBlend = 0f;
            var bank = new GameObject("Banco (reglas)").AddComponent<BankController>();
            Wire(bank, ("runner", runner), ("player", character), ("keyboard", keyboard), ("roles", roles), ("heist", heist),
                ("settings", bankSettings), ("entrance", bankParts.Entrance), ("frame", bankParts.Root), ("clickSource", bankClick));
            WireArray(bank, "counters", bankParts.Counters);
            WireArray(bank, "atms", bankParts.Atms);
            var bankHud = new GameObject("Pantalla del banco").AddComponent<BankHud>();
            Wire(bankHud, ("bank", bank));
            var bankDemo = new GameObject("Demo del banco").AddComponent<BankDemo>();
            Wire(bankDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("roles", roles), ("bank", bank),
                ("monitor", monitor));

            // H3.2: el Parador, refugio sobre la ruta del Cordón (lejos, en la misma escena): Cacho, escondite y viaje
            ParadorSceneBuilder.Parts paradorParts = ParadorSceneBuilder.Build(neighborhood, characterPrefab, materials);
            AudioSource paradorClick = Sound("Clic del Parador", null, false, 1f, 10f);
            paradorClick.spatialBlend = 0f;
            var parador = new GameObject("Parador (reglas)").AddComponent<ParadorController>();
            Wire(parador, ("runner", runner), ("player", character), ("keyboard", keyboard), ("shoulderCamera", shoulderCamera),
                ("monitor", monitor), ("heist", heist), ("bank", bank), ("custody", custody), ("settings", paradorSettings),
                ("origin", paradorParts.Origin), ("arrival", paradorParts.Arrival), ("exitMin", paradorParts.ExitMin),
                ("exitMax", paradorParts.ExitMax), ("zoneMin", paradorParts.ZoneMin), ("zoneMax", paradorParts.ZoneMax),
                ("counter", paradorParts.Counter), ("respawn", paradorParts.Respawn), ("passPoint", paradorParts.PassPoint),
                ("cityArrival", paradorParts.CityArrival), ("clickSource", paradorClick));
            Wire(custody, ("parador", parador));
            Wire(roles, ("parador", parador));
            var paradorHud = new GameObject("Pantalla del Parador").AddComponent<ParadorHud>();
            Wire(paradorHud, ("parador", parador));
            var paradorDemo = new GameObject("Demo del Parador").AddComponent<ParadorDemo>();
            Wire(paradorDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("parador", parador), ("bank", bank),
                ("hud", paradorHud));
            // H3.2 parte B: la computadora con el mercado negro y la ruleta de la timba
            var market = new GameObject("Mercado negro (computadora)").AddComponent<MarketController>();
            Wire(market, ("parador", parador), ("player", character), ("keyboard", keyboard), ("heist", heist),
                ("computer", paradorParts.Computer));
            var roulette = new GameObject("Ruleta (reglas)").AddComponent<RouletteController>();
            Wire(roulette, ("runner", runner), ("parador", parador), ("player", character), ("keyboard", keyboard),
                ("seat", paradorParts.RouletteSeat), ("wheel", paradorParts.Wheel));
            Wire(parador, ("market", market), ("roulette", roulette));
            var marketHud = new GameObject("Pantalla del mercado negro").AddComponent<MarketHud>();
            Wire(marketHud, ("market", market), ("parador", parador));
            var rouletteHud = new GameObject("Pantalla de la ruleta").AddComponent<RouletteHud>();
            Wire(rouletteHud, ("roulette", roulette), ("parador", parador), ("wheel", paradorParts.Wheel));
            Wire(paradorDemo, ("market", market), ("roulette", roulette), ("inventory", inventory));
            // H3.2 parte C: la primera misión guiada, "Vida nueva"
            var mission = new GameObject("Mision guiada (Vida nueva)").AddComponent<MissionController>();
            Wire(mission, ("runner", runner), ("parador", parador), ("monitor", monitor), ("roles", roles), ("heist", heist),
                ("fence", fence));
            Wire(parador, ("mission", mission));
            var missionDemo = new GameObject("Demo de la mision").AddComponent<MissionDemo>();
            Wire(missionDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("parador", parador), ("bank", bank),
                ("roles", roles), ("heist", heist), ("site", kiosk.Site), ("monitor", monitor), ("inventory", inventory), ("fence", fence),
                ("mission", mission));

            var gameMenu = new GameObject("Menu de Esc").AddComponent<GameMenu>();
            Wire(gameMenu, ("mission", mission));
            // GDD 3.0: mapa grande (M) con lugares, capas, fichas y GPS
            var bigMap = new GameObject("Mapa grande").AddComponent<BigMap>();
            Wire(bigMap, ("player", character), ("keyboard", keyboard), ("neighborhood", neighborhood.transform), ("heist", heist),
                ("heistSettings", heistSettings), ("fence", fence), ("bank", bank), ("police", police), ("streets", policeSettings),
                ("trash", trash), ("trashSettings", trashSettings), ("parador", parador));
            // MB.1: herramientas de prueba (teletransporte desde el mapa y vuelo con V)
            // MB.3: poses del jugador durante las acciones
            var actionPose = new GameObject("Poses del jugador").AddComponent<Litoral.Client.Heists.PlayerActionPose>();
            Wire(actionPose, ("player", character), ("heist", heist), ("roles", roles));
            // MB.3: pasos, aterrizaje y vidrio con sonidos grabados (Kenney, CC0)
            AudioSource stepSource = Sound("Pasos", character.transform, false, 1f, 10f);
            stepSource.spatialBlend = 0f;
            var footsteps = stepSource.gameObject.AddComponent<Footsteps>();
            Wire(footsteps, ("character", character), ("source", stepSource));
            WireArray(footsteps, "steps", KenneyClips("footstep_concrete"));
            WireArray(footsteps, "landings", KenneyClips("impactSoft_heavy"));
            WireArray(heist, "glassClips", KenneyClips("impactGlass_heavy"));
            var testTools = new GameObject("Herramientas de prueba").AddComponent<Litoral.Client.Pruebas.TestTools>();
            Wire(testTools, ("player", character), ("keyboard", keyboard), ("monitor", monitor), ("map", bigMap));
            var movementTrial = new GameObject("Prueba de movimiento").AddComponent<Litoral.Client.Pruebas.MovementTrial>();
            Wire(movementTrial, ("character", character), ("shoulderCamera", shoulderCamera), ("monitor", monitor));
            var testToolsDemo = new GameObject("Demo de las herramientas de prueba").AddComponent<Litoral.Client.Pruebas.TestToolsDemo>();
            Wire(testToolsDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("monitor", monitor), ("map", bigMap), ("tools", testTools));
            var hud = new GameObject("Pantalla").AddComponent<NeighborhoodHud>();
            Wire(hud, ("keyboard", keyboard));
            // H2.8: la pantalla de juego según la maqueta (GDD §17)
            var gameHud = new GameObject("Pantalla de juego").AddComponent<GameHud>();
            Wire(gameHud, ("screen", hud), ("monitor", monitor), ("roles", roles), ("player", character), ("heist", heist),
                ("fence", fence), ("fame", fame), ("police", police), ("custody", custody), ("bank", bank), ("trash", trash), ("streets", policeSettings),
                ("parador", parador), ("mission", mission));
            // GDD 3.0: códex (K) con efectos y consejos
            var codex = new GameObject("Codex").AddComponent<Litoral.Client.Codex.Codex>();
            Wire(codex, ("keyboard", keyboard), ("roles", roles), ("monitor", monitor), ("fame", fame), ("heist", heist),
                ("police", police), ("custody", custody));
            var novedades = new GameObject("Demo de las novedades").AddComponent<Litoral.Client.Pruebas.NovedadesDemo>();
            Wire(novedades, ("character", character), ("shoulderCamera", shoulderCamera), ("roles", roles), ("monitor", monitor),
                ("heist", heist), ("police", police), ("trash", trash), ("inventory", inventory), ("menu", gameMenu), ("map", bigMap),
                ("codex", codex));
            var custodyHud = new GameObject("Pantalla de la custodia").AddComponent<CustodyHud>();
            Wire(custodyHud, ("custody", custody), ("hud", hud));
            var policeHud = new GameObject("Pantalla de la policia").AddComponent<PoliceHud>();
            Wire(policeHud, ("police", police), ("hud", hud));
            var demo = new GameObject("Demo de roles").AddComponent<RolesDemo>();
            Wire(demo, ("character", character), ("shoulderCamera", shoulderCamera), ("roles", roles));
            var heistDemo = new GameObject("Demo del golpe").AddComponent<HeistDemo>();
            Wire(heistDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("roles", roles), ("heist", heist),
                ("site", kiosk.Site), ("monitor", monitor), ("inventory", inventory), ("fence", fence), ("police", police), ("custody", custody));
            // MB.2: demo de la cámara (calle, baranda del Puente, pasillo y salón del kiosco)
            var cameraDemo = new GameObject("Demo de la camara").AddComponent<Litoral.Client.Pruebas.CameraDemo>();
            Wire(cameraDemo, ("character", character), ("shoulderCamera", shoulderCamera), ("monitor", monitor), ("site", kiosk.Site));

            // MB.2: capas que la cámara atraviesa e interiores donde se acerca.
            SetCameraLayers(neighborhood);
            SetCameraLayers(paradorParts.Root);
            Transform paradorRoot = paradorParts.Root.transform;
            Vector3 insideMin = paradorRoot.InverseTransformPoint(paradorParts.InteriorMin.position);
            Vector3 insideMax = paradorRoot.InverseTransformPoint(paradorParts.InteriorMax.position);
            AddInteriorVolume(paradorRoot, (insideMin + insideMax) / 2f, insideMax - insideMin); // salón, barra y timba
            AddInteriorVolume(kiosk.Root, new Vector3(4.9f, 1.7f, 7f), new Vector3(10f, 3.4f, 14.2f)); // salón, depósito y pasillo (2,6 m)
            float bankLength = 0f;
            foreach (Transform counter in bankParts.Counters) bankLength += counter.localPosition.x;
            bankLength = bankParts.Counters.Length > 0 ? 2f * bankLength / bankParts.Counters.Length : 30f;
            AddInteriorVolume(bankParts.Root, new Vector3(bankLength / 2f, 2.6f, 7f), new Vector3(bankLength, 5.2f, 14f));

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
            // Comparación de los efectos de cámara: las mismas capturas con el perfil del barrio apagado.
            string withoutEffects = GetArgument("-sin-efectos");
            if (withoutEffects != null)
            {
                Volume volume = GameObject.Find("PostProceso").GetComponent<Volume>();
                volume.weight = 0f;
                Capture(withoutEffects);
                volume.weight = 1f;
            }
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
                ("11-kiosco-frente", KioskPoint(5.0f, -7.0f, 1.7f), KioskPoint(4.0f, 2.0f, 1.6f)),
                ("12-kiosco-salon", KioskPoint(5.6f, 1.0f, 1.75f), KioskPoint(1.6f, 6.4f, 0.9f)),
                ("13-kiosco-mostrador", KioskPoint(1.4f, 2.0f, 1.75f), KioskPoint(5.0f, 6.0f, 1.0f)),
                ("14-kiosco-deposito", KioskPoint(6.4f, 8.6f, 1.75f), KioskPoint(2.2f, 13.2f, 0.7f)),
                ("15-kiosco-pasillo", KioskPoint(8.45f, -2.0f, 1.7f), KioskPoint(8.45f, 11.5f, 1.2f)),
                ("16-reducidor-1", VanPoint(0, -2.6f, -9.5f, 1.7f), VanPoint(0, 0f, -2.5f, 1.0f)),
                ("17-reducidor-1-lejos", VanPoint(0, 7f, -26f, 3.5f), VanPoint(0, 0f, 0f, 1.0f)),
                ("18-reducidor-2", VanPoint(1, 2.6f, -9.5f, 1.7f), VanPoint(1, 0f, -2.5f, 1.0f)),
                ("19-reducidor-3", VanPoint(2, -2.6f, -9.5f, 1.7f), VanPoint(2, 0f, -2.5f, 1.0f)),
                ("20-reducidor-mesa", VanPoint(0, 0.8f, -5.6f, 1.65f), VanPoint(0, 0f, -3.0f, 0.8f)),
                ("21-banco-frente", BankPoint(20f, -13f, 2.2f), BankPoint(20f, 2f, 4.5f)),
                ("22-banco-entrando", BankPoint(20f, -1.5f, 1.75f), BankPoint(20f, 9f, 1.4f)),
                ("23-banco-salon", BankPoint(3f, 1.2f, 2.4f), BankPoint(26f, 9f, 0.8f)),
                ("24-banco-ventanillas", BankPoint(17f, 6.2f, 1.75f), BankPoint(24f, 9.6f, 1.2f)),
                ("25-banco-cajeros", BankPoint(24.5f, 5.5f, 1.75f), BankPoint(28.5f, 2.2f, 1.1f)),
                ("26-banco-boveda", BankPoint(17.5f, 7.8f, 2.0f), BankPoint(20f, 13.6f, 1.4f)),
                // H3.2: el Parador (X este, Z norte desde la esquina del predio; Y la altura)
                ("27-parador-desde-la-ruta", ParadorPoint(8f, -9f, 1.7f), ParadorPoint(50f, 34f, 4f)),
                ("28-parador-el-arco", ParadorPoint(20f, -14f, 2.2f), ParadorPoint(20f, 20f, 4f)),
                ("29-parador-galeria", ParadorPoint(31f, 18f, 1.7f), ParadorPoint(51f, 30f, 3f)),
                ("30-parador-salon", ParadorPoint(36f, 31.5f, 1.7f), ParadorPoint(50f, 42f, 1.6f)),
                ("31-parador-barra", ParadorPoint(47f, 33.5f, 1.7f), ParadorPoint(42f, 43f, 1.5f)),
                ("32-parador-timba", ParadorPoint(59.5f, 31.5f, 1.8f), ParadorPoint(65f, 41f, 1.0f)),
                ("33-parador-piezas", ParadorPoint(60f, 12f, 1.7f), ParadorPoint(76f, 30f, 2.4f)),
                ("34-parador-de-arriba", ParadorPoint(-40f, -60f, 70f), ParadorPoint(50f, 30f, 0f)),
                ("36-parador-computadora", ParadorPoint(53f, 41.2f, 1.9f), ParadorPoint(55f, 44.3f, 1.0f)),
                ("37-parador-ruleta", ParadorPoint(62.2f, 36.4f, 2.2f), ParadorPoint(64f, 38.5f, 1.0f)),
                ("35-llegada-al-puente", GameObject.Find("Llegada desde el Parador").transform.position + new Vector3(0f, 1.7f, 0f)
                    - GameObject.Find("Llegada desde el Parador").transform.forward * 4f,
                    GameObject.Find("Llegada desde el Parador").transform.position + GameObject.Find("Llegada desde el Parador").transform.forward * 60f),
            };
            Transform fenceRoot = GameObject.Find("Reducidor").transform;
            Transform van = fenceRoot.Find("Furgon del reducidor");
            foreach ((string name, Vector3 position, Vector3 look) in views)
            {
                // El furgón está en un solo lugar a la vez: para cada captura se lo lleva al lugar que se muestra.
                Transform spot = fenceRoot.GetChild(name.Contains("reducidor-2") ? 1 : name.Contains("reducidor-3") ? 2 : 0);
                van.SetPositionAndRotation(spot.position, spot.rotation);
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

        /// <summary>Punto en los ejes del banco (X a lo largo del frente desde la esquina, Z hacia adentro).</summary>
        private static Vector3 BankPoint(float x, float z, float y) =>
            GameObject.Find("Banco Ribereño (interior)").transform.TransformPoint(new Vector3(x, y, z));

        /// <summary>Punto del Parador en metros desde la esquina sudoeste del predio (x este, z norte, y altura).</summary>
        private static Vector3 ParadorPoint(float x, float z, float y) => ParadorSceneBuilder.Offset + new Vector3(x, y, z);

        /// <summary>Punto en los ejes del furgón estacionado en el lugar <paramref name="spot"/> (X derecha, Z adelante).</summary>
        private static Vector3 VanPoint(int spot, float x, float z, float y) =>
            GameObject.Find("Reducidor").transform.GetChild(spot).TransformPoint(new Vector3(x, y, z));

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro, Z arriba).</summary>
        private static Vector3 KioskPoint(float x, float y, float z) =>
            GameObject.Find("Kiosco (interior y golpe)").transform.TransformPoint(new Vector3(x, z, y));

        // ------------------------------------------------------------------ piezas

        /// <summary>
        /// Diez contenedores en lugares fijos, en la calzada junto al cordón y a lo largo de la calle (como en la
        /// ciudad), lejos de las esquinas y de las puertas del kiosco y del banco. Calles: centros en 7,5 + 90·i.
        /// </summary>
        private static Transform[] BuildDumpsters()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnArtImporter.DumpsterPrefabPath);
            var root = new GameObject("Contenedores de basura").transform;
            const float curb = 3.95f; // del centro de la calle al costado del contenedor (calzada de 9 m)
            (float x, float z, bool alongZ, float side)[] spots =
            {
                (97.5f, 35f, true, 1f), (187.5f, 125f, true, -1f), (277.5f, 215f, true, 1f), (7.5f, 305f, true, 1f),
                (97.5f, 300f, true, -1f), (60f, 97.5f, false, -1f), (240f, 97.5f, false, 1f), (150f, 277.5f, false, -1f),
                (330f, 277.5f, false, 1f), (240f, 7.5f, false, 1f),
            };
            var result = new Transform[spots.Length];
            Physics.SyncTransforms();
            for (int i = 0; i < spots.Length; i++)
            {
                (float x, float z, bool alongZ, float side) = spots[i];
                Vector3 position = alongZ ? new Vector3(x + side * curb, 0f, z) : new Vector3(x, 0f, z + side * curb);
                if (Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f)) position.y = hit.point.y;
                // El frente (donde se abre) mira a la calzada.
                float yaw = alongZ ? (side > 0f ? 90f : -90f) : (side > 0f ? 0f : 180f);
                var bin = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                bin.name = "Contenedor " + (i + 1);
                bin.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                result[i] = bin.transform;
            }
            return result;
        }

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

        /// <summary>
        /// Barandas, rejas, faroles y bancos del barrio (piezas "Detalle_" y "Mobiliario" de Blender) y las paredes que no
        /// se ven ("Invisible_": bordes del mapa, troncos) van a la capa Detalle, y los cuerpos de toda la gente a
        /// Personajes: siguen chocando, pero la cámara los atraviesa (frenar contra algo que no se ve es un salto raro).
        /// </summary>
        private static void SetCameraLayers(GameObject neighborhood)
        {
            int detail = LayerMask.NameToLayer(CameraLayers.Detail);
            int characters = LayerMask.NameToLayer(CameraLayers.Characters);
            if (detail < 0 || characters < 0) throw new System.InvalidOperationException("[Litoral] Faltan las capas de la cámara en TagManager");
            int details = 0, bodies = 0;
            foreach (Transform part in neighborhood.GetComponentsInChildren<Transform>(true))
            {
                if (!part.name.StartsWith("Detalle_") && !part.name.StartsWith("Mobiliario") && !part.name.StartsWith("Invisible_")) continue;
                part.gameObject.layer = detail;
                details++;
            }
            foreach (CharacterController body in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                body.gameObject.layer = characters;
                bodies++;
            }
            Debug.Log($"[Litoral] Capas de la cámara: {details} piezas de detalle, {bodies} cuerpos");
        }

        private static void AddInteriorVolume(Transform root, Vector3 center, Vector3 size)
        {
            var volume = new GameObject("Interior (cámara)").AddComponent<InteriorVolume>();
            volume.transform.SetParent(root, false);
            volume.Center = center;
            volume.Size = size;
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
            // Prendido (tonemapping y bloom): el supervisor lo eligió al cerrar H2 (ADR 0004).
            volume.weight = 1f;
        }

        private static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new System.InvalidOperationException($"[Litoral] {target.GetType().Name} no tiene el campo {field}");
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string KenneySounds = "Assets/Litoral/Art/Terceros/Kenney/ImpactSounds/";

        /// <summary>Las cinco variantes de un sonido de Kenney Impact Sounds (nombre_000 a nombre_004).</summary>
        private static Object[] KenneyClips(string name)
        {
            var clips = new System.Collections.Generic.List<Object>();
            for (int i = 0; i < 5; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{KenneySounds}{name}_{i:000}.ogg");
                if (clip != null) clips.Add(clip);
            }
            if (clips.Count == 0) Debug.LogWarning("[Litoral] No encontré los sonidos " + name);
            return clips.ToArray();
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
