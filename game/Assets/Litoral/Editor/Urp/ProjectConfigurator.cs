using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// Configura el proyecto después de instalar los paquetes: crea y activa
    /// el pipeline URP, fija los datos del ejecutable y genera la escena inicial.
    /// Este ensamblado solo compila cuando URP está instalado.
    /// Uso: Unity -batchmode -quit -projectPath game -executeMethod Litoral.Editor.Urp.ProjectConfigurator.Run
    /// </summary>
    public static class ProjectConfigurator
    {
        private const string SettingsFolder = "Assets/Litoral/Settings";
        private const string RendererPath = SettingsFolder + "/URP-Renderer.asset";
        private const string PipelinePath = SettingsFolder + "/URP-Pipeline.asset";

        [MenuItem("Litoral/Configurar proyecto (URP, personaje y escena)")]
        public static void Run()
        {
            PlayerConfigurator.Apply();
            ConfigureUrp();
            CharacterAssetsBuilder.Build();
            MovementTestSceneBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Proyecto configurado.");
        }

        private static void ConfigureUrp()
        {
            EditorFolders.Ensure(SettingsFolder);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log("[Litoral] URP activo: " + PipelinePath);
        }
    }
}
