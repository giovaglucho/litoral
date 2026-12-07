using Litoral.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Litoral.Editor
{
    /// <summary>
    /// Genera las escenas del proyecto por código (el supervisor no hace clics).
    /// </summary>
    public static class SceneBuilder
    {
        public const string BootScenePath = "Assets/Scenes/Boot.unity";

        [MenuItem("Litoral/Generar escena Boot")]
        public static void CreateBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.22f, 0.32f); // azul de atardecer sobre el río
            cameraObject.transform.position = new Vector3(0f, 1.6f, -10f);
            cameraObject.AddComponent<AudioListener>();

            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            new GameObject("Simulation").AddComponent<SimulationRunner>();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            if (!EditorSceneManager.SaveScene(scene, BootScenePath))
            {
                throw new System.InvalidOperationException("[Litoral] No se pudo guardar " + BootScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Escena generada: " + BootScenePath);
        }
    }
}
