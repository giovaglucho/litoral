using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// Prueba H1.2 (arte semirrealista): escena con el arte propio sobre asfalto, con sol de tarde,
    /// y capturas desde varios ángulos hechas en el editor (sin compilar el juego).
    /// Uso: Unity -batchmode -executeMethod Litoral.Editor.Urp.ArtTestSceneBuilder.BuildAndCapture -capturas &lt;carpeta&gt;
    /// </summary>
    public static class ArtTestSceneBuilder
    {
        public const string ScenePath = "Assets/Litoral/Scenes/PruebaArte.unity";
        private const string Folder = "Assets/Litoral/Pruebas/Arte";

        [MenuItem("Litoral/Generar prueba de arte")]
        public static void Build()
        {
            ProjectConfigurator.ConfigureUrp();
            GameObject carPrefab = OwnArtImporter.ImportCar();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorFolders.Ensure(Folder);

            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, -50f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Asfalto";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<Renderer>().sharedMaterial = Lit("Asfalto", new Color(0.21f, 0.21f, 0.2f), 0.12f);

            var probe = new GameObject("Reflejos").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 1.5f, 0f);
            probe.size = new Vector3(80f, 30f, 80f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;

            var car = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            car.transform.position = Vector3.zero;

            var cameraObject = new GameObject("Camara") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.1f;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            cameraObject.transform.position = new Vector3(4.5f, 1.6f, 4.5f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.6f, 0f));

            BuildPostProcessing();
            DynamicGI.UpdateEnvironment();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + ScenePath);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + ScenePath);
        }

        public static void BuildAndCapture()
        {
            Build();
            string folder = GetArgument("-capturas") ?? "../builds/arte/unity";
            Capture(folder);
        }

        [MenuItem("Litoral/Capturar prueba de arte")]
        public static void CaptureFromMenu() => Capture("../builds/arte/unity");

        private static void Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            Camera camera = Camera.main;
            var probe = Object.FindFirstObjectByType<ReflectionProbe>();
            var target = new Vector3(0f, 0.6f, 0f);
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);

            (string name, Vector3 position)[] views =
            {
                ("frente-izq", new Vector3(-4.2f, 1.5f, 5.6f)),
                ("costado", new Vector3(-7.2f, 1.3f, 0.2f)),
                ("cola-der", new Vector3(4.6f, 1.8f, -5.4f)),
                ("frente-der-alto", new Vector3(5.2f, 3.2f, 4.4f)),
                ("detalle-rueda", new Vector3(-2.6f, 0.7f, 2.4f)),
            };
            for (int i = 0; i < views.Length; i++)
            {
                camera.transform.position = views[i].position;
                camera.transform.LookAt(i == 4 ? new Vector3(-0.6f, 0.4f, 1.1f) : target);
                if (probe != null) probe.RenderProbe();
                camera.Render();
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                image.Apply();
                string path = Path.Combine(folder, $"{i + 1:00}-{views[i].name}.png");
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log("[Litoral] Captura: " + Path.GetFullPath(path));
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(image);
            texture.Release();
        }

        private static Material Lit(string name, Color color, float smoothness)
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
            EditorUtility.SetDirty(material);
            return material;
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
