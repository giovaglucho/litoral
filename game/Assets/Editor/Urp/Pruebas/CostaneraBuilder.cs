using System.Collections.Generic;
using Litoral.Client.Pruebas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Litoral.Editor.Urp.Pruebas
{
    /// <summary>
    /// Prueba H1.1 (descartable): genera un tramo de costanera estilizado para medir FPS en el navegador.
    /// Ejes: +X a lo largo de la costanera, +Z hacia el río. Todo se arma con formas simples y texturas por código.
    /// Uso: Unity -batchmode -quit -projectPath game -executeMethod Litoral.Editor.Urp.Pruebas.CostaneraBuilder.Build
    /// </summary>
    public static class CostaneraBuilder
    {
        public const string Folder = "Assets/Pruebas/Costanera";
        public const string ScenePath = Folder + "/Costanera.unity";

        private const float WaterLevel = -3f;
        private const float StretchHalfLength = 240f;
        private const float SegmentLength = 20f;

        private static System.Random random;
        private static string meshAssetPath;
        private static Shader litShader;

        [MenuItem("Litoral/Pruebas/Generar costanera (H1.1)")]
        public static void Build()
        {
            random = new System.Random(1810);
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) throw new System.InvalidOperationException("[Litoral] No encontré el shader URP Lit.");

            AssetDatabase.DeleteAsset(Folder);
            if (!AssetDatabase.IsValidFolder("Assets/Pruebas")) AssetDatabase.CreateFolder("Assets", "Pruebas");
            AssetDatabase.CreateFolder("Assets/Pruebas", "Costanera");
            AssetDatabase.CreateFolder(Folder, "Materiales");
            AssetDatabase.CreateFolder(Folder, "Texturas");

            meshAssetPath = Folder + "/Mallas.asset";
            AssetDatabase.CreateAsset(new Mesh { name = "Mallas de la costanera" }, meshAssetPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var m = CreateMaterials();

            ConfigurePipeline();
            CreateEnvironment(m);
            CreateGroundAndRiver(m);
            CreateStreetAndPromenade(m);
            CreateStreetFurniture(m);
            CreateBuildings(m);
            CreateLandmarks(m);
            CreateIslands(m);
            CreateCamera();

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);

            BakeEnvironmentLighting(scene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(SceneBuilder.BootScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Costanera generada: " + ScenePath);
        }

        // ---------- Materiales ----------

        private sealed class Materials
        {
            public Material Ground, Water, Road, Sidewalk, Promenade, Grass, Concrete, Curb, Roof, Metal,
                Trunk, Leaves, LampGlow, Wood, Silo, Stone, IslandGround, IslandTrees, BridgeWhite, CarGlass;
            public Material[] Facades;
            public Material[] Cars;
        }

        private static Materials CreateMaterials()
        {
            string t = Folder + "/Texturas/";
            var facadeAlbedo = ProceduralTextures.Facade(t + "Fachada.png", emission: false, seed: 7);
            var facadeLights = ProceduralTextures.Facade(t + "FachadaLuces.png", emission: true, seed: 7);
            var paving = ProceduralTextures.Paving(t + "Baldosas.png", new Color(0.78f, 0.74f, 0.68f));

            var m = new Materials
            {
                Ground = Lit("Tierra", Color.white, 0.1f, ProceduralTextures.Noise(t + "Tierra.png", new Color(0.42f, 0.45f, 0.3f), 0.15f, 6f)),
                Road = Lit("Calle", Color.white, 0.25f, ProceduralTextures.Road(t + "Calle.png")),
                Sidewalk = Lit("Vereda", new Color(0.85f, 0.85f, 0.85f), 0.15f, paving),
                Promenade = Lit("Paseo", Color.white, 0.2f, paving),
                Grass = Lit("Pasto", Color.white, 0.05f, ProceduralTextures.Noise(t + "Pasto.png", new Color(0.33f, 0.5f, 0.22f), 0.2f, 10f)),
                Concrete = Lit("Hormigon", Color.white, 0.1f, ProceduralTextures.Noise(t + "Hormigon.png", new Color(0.6f, 0.58f, 0.55f), 0.12f, 8f)),
                Curb = Lit("Cordon", new Color(0.72f, 0.72f, 0.7f), 0.1f),
                Roof = Lit("Techo", Color.white, 0.1f, ProceduralTextures.Noise(t + "Techo.png", new Color(0.32f, 0.31f, 0.3f), 0.15f, 12f)),
                Metal = Lit("Metal", new Color(0.12f, 0.16f, 0.2f), 0.5f),
                Trunk = Lit("Tronco", new Color(0.35f, 0.25f, 0.18f), 0.1f),
                Leaves = Lit("Copa", new Color(0.25f, 0.45f, 0.2f), 0.05f),
                LampGlow = Lit("Farol", new Color(1f, 0.9f, 0.7f), 0.5f),
                Wood = Lit("Madera", new Color(0.55f, 0.38f, 0.22f), 0.2f),
                Silo = Lit("Silo", new Color(0.82f, 0.8f, 0.74f), 0.15f),
                Stone = Lit("Piedra", new Color(0.86f, 0.82f, 0.74f), 0.2f),
                IslandGround = Lit("Isla", new Color(0.35f, 0.42f, 0.25f), 0.05f),
                IslandTrees = Lit("Monte", new Color(0.2f, 0.33f, 0.18f), 0.05f),
                BridgeWhite = Lit("Puente", new Color(0.9f, 0.9f, 0.88f), 0.3f),
                CarGlass = Lit("Parabrisas", new Color(0.1f, 0.13f, 0.17f), 0.85f),
            };
            Emissive(m.LampGlow, new Color(1f, 0.85f, 0.6f) * 6f);

            m.Water = Lit("Rio", new Color(0.3f, 0.34f, 0.32f), 0.93f);
            m.Water.SetTexture("_BumpMap", ProceduralTextures.WaterNormal(t + "Olas.png"));
            m.Water.SetFloat("_BumpScale", 0.6f);
            m.Water.SetTextureScale("_BaseMap", Vector2.one);
            m.Water.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m.Water);

            var tints = new[]
            {
                ("Crema", new Color(0.93f, 0.86f, 0.72f)), ("Ladrillo", new Color(0.74f, 0.45f, 0.34f)),
                ("Gris", new Color(0.64f, 0.65f, 0.68f)), ("Celeste", new Color(0.64f, 0.76f, 0.82f)),
                ("Blanco", new Color(0.96f, 0.95f, 0.93f)),
            };
            m.Facades = new Material[tints.Length];
            for (int i = 0; i < tints.Length; i++)
            {
                m.Facades[i] = Lit("Fachada" + tints[i].Item1, tints[i].Item2, 0.25f, facadeAlbedo);
                Emissive(m.Facades[i], Color.white * 1.4f, facadeLights);
            }

            var carColors = new[]
            {
                new Color(0.75f, 0.12f, 0.1f), new Color(0.12f, 0.3f, 0.65f), new Color(0.9f, 0.9f, 0.88f),
                new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.15f, 0.16f), new Color(0.2f, 0.5f, 0.35f),
            };
            m.Cars = new Material[carColors.Length];
            for (int i = 0; i < carColors.Length; i++) m.Cars[i] = Lit("Auto" + i, carColors[i], 0.7f);
            return m;
        }

        private static Material Lit(string name, Color color, float smoothness, Texture2D baseMap = null)
        {
            var material = new Material(litShader) { name = name };
            material.SetColor("_BaseColor", color);
            if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, $"{Folder}/Materiales/{name}.mat");
            return material;
        }

        private static void Emissive(Material material, Color hdrColor, Texture2D map = null)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", hdrColor);
            if (map != null) material.SetTexture("_EmissionMap", map);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
        }

        // ---------- Escena ----------

        private static void ConfigurePipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.shadowDistance = 90f;
                pipeline.shadowCascadeCount = 2;
                pipeline.maxAdditionalLightsCount = 8;
                EditorUtility.SetDirty(pipeline);
            }
        }

        private static void CreateEnvironment(Materials m)
        {
            var sunObject = new GameObject("Sol");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.74f, 0.52f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(14f, 205f, 0f); // bajo, sobre el río

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "Cielo" };
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 1.35f);
            sky.SetFloat("_Exposure", 1.25f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.6f, 0.75f));
            AssetDatabase.CreateAsset(sky, $"{Folder}/Materiales/Cielo.mat");

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.55f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.5f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.64f, 0.56f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 1100f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Folder + "/PostProceso.asset");
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.7f);
            var tonemapping = profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.ACES);
            var colors = profile.Add<ColorAdjustments>();
            colors.postExposure.Override(0.35f);
            colors.saturation.Override(12f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);

            var volume = new GameObject("Post proceso").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void CreateGroundAndRiver(Materials m)
        {
            Transform root = Group("Suelo y río");
            MeshBox("Tierra", root, new Vector3(0f, -1f, -743f), new Vector3(3000f, 1f, 1514f), new Vector2(8f, 8f), m.Ground);

            var water = MeshBox("Rio", root, new Vector3(0f, WaterLevel - 1f, 757f), new Vector3(3000f, 1f, 1486f), new Vector2(18f, 18f), m.Water);
            GameObjectUtility.SetStaticEditorFlags(water, 0);
            Object.DestroyImmediate(water.GetComponent<Collider>()); // al agua se cae (y la prueba de movimiento reaparece)
            water.AddComponent<WaterScroller>();

            // Barranca de hormigón entre el paseo y el agua, en tramos (mejor recorte por cámara).
            for (float x = -1500f; x < 1500f; x += 100f)
            {
                MeshBox("Barranca", root, new Vector3(x + 50f, WaterLevel - 1f, 14.5f), new Vector3(100f, 1.15f - WaterLevel, 1f), new Vector2(4f, 4f), m.Concrete);
            }
        }

        private static void CreateStreetAndPromenade(Materials m)
        {
            Transform root = Group("Calle y paseo");
            for (float x = -StretchHalfLength; x < StretchHalfLength; x += SegmentLength)
            {
                float cx = x + SegmentLength * 0.5f;
                MeshBox("Calle", root, new Vector3(cx, 0f, -3f), new Vector3(SegmentLength, 0.03f, 14f), new Vector2(SegmentLength, 14f), m.Road);
                MeshBox("Vereda", root, new Vector3(cx, 0f, -13f), new Vector3(SegmentLength, 0.15f, 6f), new Vector2(4f, 4f), m.Sidewalk);
                MeshBox("Cantero", root, new Vector3(cx, 0f, 5.5f), new Vector3(SegmentLength, 0.15f, 3f), new Vector2(6f, 6f), m.Grass);
                MeshBox("Paseo", root, new Vector3(cx, 0f, 10.5f), new Vector3(SegmentLength, 0.15f, 7f), new Vector2(4f, 4f), m.Promenade);
                MeshBox("Cordon", root, new Vector3(cx, 0f, -9.95f), new Vector3(SegmentLength, 0.16f, 0.2f), new Vector2(4f, 4f), m.Curb);
                MeshBox("Cordon", root, new Vector3(cx, 0f, 3.95f), new Vector3(SegmentLength, 0.16f, 0.2f), new Vector2(4f, 4f), m.Curb);

                // Baranda: pasamanos por tramo y parantes cada 2,5 m.
                MeshBox("Pasamanos", root, new Vector3(cx, 1.15f, 13.8f), new Vector3(SegmentLength, 0.08f, 0.12f), new Vector2(4f, 4f), m.Metal);
                MeshBox("Travesano", root, new Vector3(cx, 0.65f, 13.8f), new Vector3(SegmentLength, 0.05f, 0.06f), new Vector2(4f, 4f), m.Metal);
                for (float px = x; px < x + SegmentLength; px += 2.5f)
                {
                    Primitive(PrimitiveType.Cube, "Parante", root, new Vector3(px, 0.67f, 13.8f), new Vector3(0.08f, 1.05f, 0.08f), m.Metal);
                }
            }
        }

        private static void CreateStreetFurniture(Materials m)
        {
            Transform lamps = Group("Faroles");
            int index = 0;
            for (float x = -StretchHalfLength + 8f; x < StretchHalfLength; x += 16f, index++)
            {
                Primitive(PrimitiveType.Cylinder, "Poste", lamps, new Vector3(x, 3.1f, 7.6f), new Vector3(0.18f, 3f, 0.18f), m.Metal);
                Primitive(PrimitiveType.Cube, "Brazo", lamps, new Vector3(x, 6f, 8.2f), new Vector3(0.1f, 0.1f, 1.3f), m.Metal);
                Primitive(PrimitiveType.Sphere, "Lampara", lamps, new Vector3(x, 5.85f, 8.8f), new Vector3(0.5f, 0.35f, 0.5f), m.LampGlow);
                if (index % 2 == 0)
                {
                    var lightObject = new GameObject("Luz farol");
                    lightObject.transform.SetParent(lamps, false);
                    lightObject.transform.position = new Vector3(x, 5.5f, 8.8f);
                    var light = lightObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.78f, 0.5f);
                    light.range = 16f;
                    light.intensity = 4f;
                    light.shadows = LightShadows.None;
                }
            }

            Transform trees = Group("Arboles");
            for (float x = -StretchHalfLength + 4f; x < StretchHalfLength; x += 12f)
            {
                float height = Range(2.6f, 3.4f);
                float crown = Range(3.2f, 4.4f);
                Primitive(PrimitiveType.Cylinder, "Tronco", trees, new Vector3(x, height * 0.5f + 0.15f, 5.5f), new Vector3(0.35f, height * 0.5f, 0.35f), m.Trunk);
                Primitive(PrimitiveType.Sphere, "Copa", trees, new Vector3(x, height + crown * 0.35f, 5.5f), new Vector3(crown, crown * 0.85f, crown), m.Leaves);
            }

            Transform benches = Group("Bancos");
            for (float x = -StretchHalfLength + 12f; x < StretchHalfLength; x += 24f)
            {
                Primitive(PrimitiveType.Cube, "Asiento", benches, new Vector3(x, 0.6f, 12.9f), new Vector3(1.9f, 0.1f, 0.5f), m.Wood);
                Primitive(PrimitiveType.Cube, "Respaldo", benches, new Vector3(x, 0.95f, 13.15f), new Vector3(1.9f, 0.5f, 0.08f), m.Wood);
                Primitive(PrimitiveType.Cube, "Pata", benches, new Vector3(x - 0.8f, 0.37f, 12.9f), new Vector3(0.08f, 0.45f, 0.45f), m.Metal);
                Primitive(PrimitiveType.Cube, "Pata", benches, new Vector3(x + 0.8f, 0.37f, 12.9f), new Vector3(0.08f, 0.45f, 0.45f), m.Metal);
            }

            Transform cars = Group("Autos estacionados");
            foreach (float laneZ in new[] { -8.6f, 2.6f })
            {
                for (float x = -StretchHalfLength + 6f; x < StretchHalfLength - 6f; x += Range(6f, 16f))
                {
                    if (random.NextDouble() < 0.35) continue;
                    var body = m.Cars[random.Next(m.Cars.Length)];
                    Primitive(PrimitiveType.Cube, "Carroceria", cars, new Vector3(x, 0.65f, laneZ), new Vector3(4.2f, 0.75f, 1.8f), body);
                    Primitive(PrimitiveType.Cube, "Cabina", cars, new Vector3(x - 0.2f, 1.3f, laneZ), new Vector3(2.3f, 0.6f, 1.65f), m.CarGlass);
                    for (int w = 0; w < 4; w++)
                    {
                        float wx = x + (w < 2 ? -1.35f : 1.35f);
                        float wz = laneZ + (w % 2 == 0 ? -0.85f : 0.85f);
                        Primitive(PrimitiveType.Cylinder, "Rueda", cars, new Vector3(wx, 0.33f, wz), new Vector3(0.66f, 0.12f, 0.66f), m.Metal, Quaternion.Euler(90f, 0f, 0f));
                    }
                }
            }
        }

        private static void CreateBuildings(Materials m)
        {
            Transform root = Group("Edificios");
            var crossStreets = new List<Vector2> { new Vector2(-160f, -146f), new Vector2(-110f, -60f), new Vector2(40f, 54f), new Vector2(150f, 164f) };

            BuildingRow(root, m, frontZ: -16f, from: -260f, to: 260f, minFloors: 3, maxFloors: 14, depth: 18f, gapChance: 0f, crossStreets);
            BuildingRow(root, m, frontZ: -40f, from: -260f, to: 260f, minFloors: 5, maxFloors: 22, depth: 18f, gapChance: 0.15f, crossStreets);
            BuildingRow(root, m, frontZ: -75f, from: -300f, to: 300f, minFloors: 12, maxFloors: 36, depth: 22f, gapChance: 0.45f, crossStreets);
        }

        private static void BuildingRow(Transform root, Materials m, float frontZ, float from, float to, int minFloors, int maxFloors, float depth, float gapChance, List<Vector2> gaps)
        {
            float x = from;
            while (x < to)
            {
                Vector2 gap = gaps.Find(g => x >= g.x && x < g.y);
                if (gap != Vector2.zero)
                {
                    x = gap.y;
                    continue;
                }

                float width = 3f * random.Next(4, 10); // múltiplo de 3 m = ventanas enteras
                if (random.NextDouble() < gapChance)
                {
                    x += width;
                    continue;
                }

                float height = 3f * random.Next(minFloors, maxFloors + 1);
                float buildingDepth = depth + Range(-4f, 4f);
                var uvOffset = new Vector2(random.Next(8) / 8f, random.Next(8) / 8f);
                var facade = m.Facades[random.Next(m.Facades.Length)];
                MeshBox("Edificio", root, new Vector3(x + width * 0.5f, 0f, frontZ - buildingDepth * 0.5f),
                    new Vector3(width, height, buildingDepth), new Vector2(24f, 24f), facade, m.Roof, uvOffset);
                x += width;
            }
        }

        private static void CreateLandmarks(Materials m)
        {
            // Monumento genérico: torre y galería sobre una plaza seca.
            Transform monument = Group("Monumento");
            MeshBox("Plaza", monument, new Vector3(-85f, 0f, -30f), new Vector3(50f, 0.3f, 28f), new Vector2(4f, 4f), m.Promenade);
            MeshBox("Torre", monument, new Vector3(-85f, 0.3f, -36f), new Vector3(7f, 58f, 7f), new Vector2(6f, 6f), m.Stone);
            MeshBox("Galeria", monument, new Vector3(-85f, 0.3f, -24f), new Vector3(36f, 9f, 5f), new Vector2(6f, 6f), m.Stone);
            for (int i = 0; i < 7; i++)
            {
                Primitive(PrimitiveType.Cube, "Pilar", monument, new Vector3(-100f + i * 5f, 4f, -21.2f), new Vector3(1.2f, 7.4f, 1.2f), m.Stone);
            }

            // Silos del puerto, al oeste.
            Transform silos = Group("Silos");
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 5; col++)
            {
                Primitive(PrimitiveType.Cylinder, "Silo", silos, new Vector3(-330f + col * 9.5f, 17.5f, -6f + row * 9.5f), new Vector3(9f, 17.5f, 9f), m.Silo);
            }
            MeshBox("Torre de carga", silos, new Vector3(-350f, 0f, -1f), new Vector3(12f, 48f, 14f), new Vector2(6f, 6f), m.Silo);
            MeshBox("Galeria de silos", silos, new Vector3(-311f, 35f, -1f), new Vector3(46f, 4f, 22f), new Vector2(6f, 6f), m.Silo);

            // Puente atirantado estilizado, al este, cruzando hacia las islas.
            Transform bridge = Group("Puente");
            const float bx = 440f, deckY = 22f;
            MeshBox("Tablero", bridge, new Vector3(bx, deckY, 440f), new Vector3(18f, 2f, 900f), new Vector2(6f, 6f), m.Concrete);
            var ramp = MeshBox("Rampa", bridge, new Vector3(bx, 10.5f, -50f), new Vector3(18f, 2f, 125f), new Vector2(6f, 6f), m.Concrete);
            ramp.transform.rotation = Quaternion.Euler(-10.5f, 0f, 0f);
            for (float z = 40f; z < 900f; z += 50f)
            {
                if (Mathf.Abs(z - 260f) < 30f || Mathf.Abs(z - 600f) < 30f) continue;
                Primitive(PrimitiveType.Cylinder, "Pila", bridge, new Vector3(bx, (WaterLevel + deckY) * 0.5f, z), new Vector3(3f, (deckY - WaterLevel) * 0.5f, 3f), m.Concrete);
            }
            foreach (float tz in new[] { 260f, 600f })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    MeshBox("Pilon", bridge, new Vector3(bx + side * 8f, WaterLevel, tz), new Vector3(3f, 95f, 4f), new Vector2(6f, 6f), m.BridgeWhite);
                    Vector3 top = new Vector3(bx + side * 8f, WaterLevel + 90f, tz);
                    for (int k = 1; k <= 8; k++)
                    {
                        foreach (float dir in new[] { -1f, 1f })
                        {
                            Cable(bridge, top, new Vector3(bx + side * 8.5f, deckY + 2f, tz + dir * k * 16f), m.BridgeWhite);
                        }
                    }
                }
                MeshBox("Viga", bridge, new Vector3(bx, WaterLevel + 80f, tz), new Vector3(19f, 3f, 3f), new Vector2(6f, 6f), m.BridgeWhite);
            }
        }

        private static void CreateIslands(Materials m)
        {
            Transform root = Group("Islas");
            for (int i = 0; i < 7; i++)
            {
                float x = -900f + i * 290f + Range(-60f, 60f);
                float z = Range(340f, 480f);
                float sx = Range(140f, 260f), sz = Range(60f, 120f);
                Primitive(PrimitiveType.Sphere, "Isla", root, new Vector3(x, WaterLevel, z), new Vector3(sx, 7f, sz), m.IslandGround);
                for (int t = 0; t < 14; t++)
                {
                    float tx = x + Range(-0.35f, 0.35f) * sx;
                    float tz = z + Range(-0.3f, 0.3f) * sz;
                    float s = Range(9f, 16f);
                    Primitive(PrimitiveType.Sphere, "Monte", root, new Vector3(tx, WaterLevel + 3f + s * 0.25f, tz), new Vector3(s * 1.6f, s, s * 1.4f), m.IslandTrees);
                }
            }
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 2000f;
            camera.fieldOfView = 60f;
            cameraObject.AddComponent<AudioListener>();
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // Recorrido: paseo hacia el este, vuelta por la calle con un tramo alto (vista de dron).
            var path = new[]
            {
                new Vector3(-215f, 1.7f, 10.5f), new Vector3(-120f, 1.7f, 10.5f), new Vector3(0f, 1.7f, 10.5f),
                new Vector3(120f, 1.7f, 10.5f), new Vector3(205f, 2f, 10.5f), new Vector3(235f, 5f, 3f),
                new Vector3(210f, 6f, -3f), new Vector3(120f, 12f, -3f), new Vector3(20f, 32f, 4f),
                new Vector3(-80f, 18f, -3f), new Vector3(-170f, 4f, -3f), new Vector3(-230f, 3f, -2f),
                new Vector3(-245f, 2.5f, 6f),
            };
            var flythrough = cameraObject.AddComponent<BenchmarkFlythrough>();
            flythrough.Configure(path, 70f);
            cameraObject.AddComponent<FrameRateMeter>().Configure(flythrough);
        }

        private static void BakeEnvironmentLighting(Scene scene)
        {
            // Sin luz horneada: solo se generan el reflejo del cielo y la luz ambiente.
            var settings = new LightingSettings { name = "Iluminacion", bakedGI = false, realtimeGI = false };
            AssetDatabase.CreateAsset(settings, Folder + "/Iluminacion.lighting");
            Lightmapping.lightingSettings = settings;
            if (!Lightmapping.Bake()) Debug.LogWarning("[Litoral] No se pudo generar el reflejo del cielo.");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------- Ayudas ----------

        private static Transform Group(string name) => new GameObject(name).transform;

        private static float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        internal static GameObject MeshBox(string name, Transform parent, Vector3 bottomCenter, Vector3 size, Vector2 metersPerTile,
            Material side, Material top = null, Vector2 uvOffset = default)
        {
            bool split = top != null;
            var mesh = BoxMeshFactory.Create(name, size, metersPerTile, uvOffset, split);
            AssetDatabase.AddObjectToAsset(mesh, meshAssetPath);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCenter;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = split ? new[] { side, top } : new[] { side };
            go.AddComponent<BoxCollider>();
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        internal static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(type); // conserva su colisión (la usa la prueba de movimiento)
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static void Cable(Transform parent, Vector3 from, Vector3 to, Material material)
        {
            Vector3 delta = to - from;
            Primitive(PrimitiveType.Cube, "Tirante", parent, from + delta * 0.5f, new Vector3(0.25f, 0.25f, delta.magnitude), material, Quaternion.LookRotation(delta));
        }
    }
}
