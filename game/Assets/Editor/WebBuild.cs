using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Build Web por línea de comandos.
    /// Uso: Unity -batchmode -quit -projectPath game -buildTarget WebGL
    ///      -executeMethod Litoral.Editor.WebBuild.Build -buildOutput &lt;carpeta&gt;
    /// </summary>
    public static class WebBuild
    {
        private const string DefaultOutput = "Build/Web";

        [MenuItem("Litoral/Build Web")]
        public static void Build()
        {
            string output = GetArgument("-buildOutput") ?? DefaultOutput;
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("[Litoral] No hay escenas en Build Settings. Correr tools/setup-project.ps1.");
            }

            // Local: sin compresión, cualquier servidor estático la sirve.
            // Publicada (-webPublish): gzip con descompresión en el navegador, porque servidores
            // como GitHub Pages no permiten configurar los encabezados de compresión.
            bool publish = Environment.GetCommandLineArgs().Contains("-webPublish");
            PlayerSettings.WebGL.compressionFormat = publish ? WebGLCompressionFormat.Gzip : WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = publish;
            PlayerSettings.productName = "Litoral";
            PlayerSettings.companyName = "Litoral";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            Directory.CreateDirectory(output);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[Litoral] Build Web: {summary.result}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception("[Litoral] La build web falló: " + summary.result);
            }
        }

        private static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }
    }
}
