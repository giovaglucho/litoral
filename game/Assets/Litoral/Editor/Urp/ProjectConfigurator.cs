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

        /// <summary>Calidad de escritorio: sombras nítidas hasta 80 m en 4 cascadas, suaves, y MSAA x4.</summary>
        private static void ApplyDesktopQuality(UniversalRenderPipelineAsset pipeline)
        {
            pipeline.shadowDistance = 80f;
            pipeline.shadowCascadeCount = 4;
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = true;
            var serialized = new SerializedObject(pipeline);
            serialized.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            serialized.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 2048;
            serialized.FindProperty("m_SoftShadowsSupported").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        public static void ConfigureUrp()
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

            // Efectos de cámara (post-procesado): hacen falta para el parte en blanco y negro (H2.7).
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData != null && rendererData.postProcessData == null)
            {
                rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                EditorUtility.SetDirty(rendererData);
                AssetDatabase.SaveAssets();
            }

            ApplyDesktopQuality(pipeline);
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
