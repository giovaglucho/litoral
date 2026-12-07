using System.IO;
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
    /// Prueba H1.2 (arte semirrealista): la esquina de la Ciudad con autos estacionados, sol de tarde
    /// y un recorrido de cámara que mide FPS (ArtBenchmark). También saca capturas desde el editor.
    /// Uso: Unity -batchmode -executeMethod Litoral.Editor.Urp.ArtTestSceneBuilder.BuildAndCapture -capturas &lt;carpeta&gt;
    /// En Unity, X = este y Z = norte; el centro del cruce es el origen.
    /// </summary>
    public static class ArtTestSceneBuilder
    {
        public const string ScenePath = "Assets/Litoral/Scenes/PruebaArte.unity";
        private const string Folder = "Assets/Litoral/Pruebas/Arte";

        // Recorrido de la medición: posición de la cámara y punto al que mira.
        private static readonly (Vector3 pos, Vector3 look)[] Route =
        {
            (new Vector3(-3f, 1.7f, -16f), new Vector3(6f, 3f, 8f)),
            (new Vector3(-2f, 1.7f, -5f), new Vector3(10f, 3f, 10f)),
            (new Vector3(2f, 1.7f, 2.5f), new Vector3(20f, 2.5f, 7f)),
            (new Vector3(14f, 1.7f, 2.5f), new Vector3(25f, 3f, 9f)),
            (new Vector3(30f, 1.7f, 3f), new Vector3(32f, 4f, 10f)),
            (new Vector3(36f, 3f, -2f), new Vector3(10f, 2f, 0f)),
            (new Vector3(20f, 8f, -12f), new Vector3(0f, 0f, 0f)),
            (new Vector3(0f, 14f, -24f), new Vector3(0f, 0f, 5f)),
            (new Vector3(-20f, 10f, -14f), new Vector3(0f, 2f, 6f)),
            (new Vector3(-26f, 2f, -2.5f), new Vector3(0f, 2f, 0f)),
            (new Vector3(-12f, 1.7f, 2f), new Vector3(3f, 2f, 20f)),
            (new Vector3(-3f, 1.7f, 10f), new Vector3(-3f, 2f, 30f)),
            (new Vector3(-2.5f, 1.7f, 30f), new Vector3(10f, 3f, 25f)),
            (new Vector3(2f, 4f, 36f), new Vector3(0f, 2f, 0f)),
            (new Vector3(0f, 2.5f, 10f), new Vector3(0f, 1.5f, -20f)),
            (new Vector3(-3f, 1.7f, -16f), new Vector3(6f, 3f, 8f)),
        };

        // Autos estacionados junto al cordón: posición y hacia dónde miran (grados).
        private static readonly (Vector3 pos, float yaw)[] ParkedCars =
        {
            (new Vector3(-22f, 0f, 3.4f), 90f),
            (new Vector3(-3.4f, 0f, 20f), 0f),
            (new Vector3(3.4f, 0f, -14f), 180f),
            (new Vector3(20f, 0f, -3.4f), 270f),
        };

        // Gente parada en la vereda (personaje propio): posición y hacia dónde mira (grados).
        private static readonly (Vector3 pos, float yaw)[] Pedestrians =
        {
            (new Vector3(5.6f, 0.15f, 9.8f), 235f),
            (new Vector3(-6.2f, 0.15f, 13f), 160f),
        };

        [MenuItem("Litoral/Generar prueba de arte")]
        public static void Build()
        {
            ProjectConfigurator.ConfigureUrp();
            GameObject carPrefab = OwnArtImporter.ImportCar();
            GameObject cornerPrefab = OwnArtImporter.ImportCorner();
            GameObject characterPrefab = CharacterAssetsBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorFolders.Ensure(Folder);

            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.78f, 0.84f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 220f;

            var corner = (GameObject)PrefabUtility.InstantiatePrefab(cornerPrefab);
            corner.transform.position = Vector3.zero;
            foreach ((Vector3 pos, float yaw) in ParkedCars)
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
                car.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }

            foreach ((Vector3 pos, float yaw) in Pedestrians)
            {
                var person = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
                person.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }

            var probe = new GameObject("Reflejos").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 3f, 0f);
            probe.size = new Vector3(90f, 40f, 90f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;

            var cameraObject = new GameObject("Camara") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            cameraObject.transform.position = Route[0].pos;
            cameraObject.transform.LookAt(Route[0].look);

            var benchmark = new GameObject("Medicion").AddComponent<ArtBenchmark>();
            var serialized = new SerializedObject(benchmark);
            serialized.FindProperty("viewCamera").objectReferenceValue = camera;
            SerializedProperty route = serialized.FindProperty("route");
            route.arraySize = Route.Length;
            for (int i = 0; i < Route.Length; i++)
            {
                SerializedProperty point = route.GetArrayElementAtIndex(i);
                point.FindPropertyRelative("position").vector3Value = Route[i].pos;
                point.FindPropertyRelative("lookAt").vector3Value = Route[i].look;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildPostProcessing();
            DynamicGI.UpdateEnvironment();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);
            }
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(MovementTestSceneBuilder.ScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + ScenePath);
        }

        public static void BuildAndCapture()
        {
            Build();
            Capture(GetArgument("-capturas") ?? "../builds/arte/unity");
        }

        [MenuItem("Litoral/Capturar prueba de arte")]
        public static void CaptureFromMenu() => Capture("../builds/arte/unity");

        private static void Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
            Camera camera = Camera.main;
            var probe = Object.FindAnyObjectByType<ReflectionProbe>();
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);

            (string name, Vector3 position, Vector3 look)[] views =
            {
                ("01-esquina-kiosco", new Vector3(-3f, 1.7f, -6.5f), new Vector3(9f, 3f, 9f)),
                ("02-por-la-vereda", new Vector3(6.2f, 1.65f, 30f), new Vector3(6f, 2.2f, 8f)),
                ("03-auto-y-casa", new Vector3(-27f, 1.6f, -0.5f), new Vector3(-20f, 1f, 5f)),
                ("04-alto", new Vector3(-16f, 14f, -18f), new Vector3(5f, 0f, 5f)),
                ("05-calle-norte", new Vector3(0f, 1.7f, -2f), new Vector3(-2f, 2f, 30f)),
                ("06-personaje", new Vector3(3.4f, 1.55f, 7.6f), new Vector3(5.6f, 1.05f, 9.8f)),
                ("07-personaje-cerca", new Vector3(4.75f, 1.6f, 8.85f), new Vector3(5.6f, 1.45f, 9.8f)),
            };
            // En el editor los Animator no corren solos: se avanzan a mano para que no queden en pose de armado
            foreach (Animator animator in Object.FindObjectsByType<Animator>())
            {
                animator.Rebind();
                animator.Update(0f);
                for (int i = 0; i < 20; i++) animator.Update(0.05f);
            }
            for (int i = 0; i < views.Length; i++)
            {
                camera.transform.position = views[i].position;
                camera.transform.LookAt(views[i].look);
                if (probe != null) probe.RenderProbe();
                camera.Render();
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                image.Apply();
                string path = Path.Combine(folder, views[i].name + ".png");
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("[Litoral] Captura: " + Path.GetFullPath(path));
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(image);
            texture.Release();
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
                bloom.intensity.Override(0.25f);
                bloom.threshold.Override(1.1f);
                profile.Add<ColorAdjustments>(true).postExposure.Override(0.35f);
                foreach (VolumeComponent component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }
            var volume = new GameObject("PostProceso").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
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
