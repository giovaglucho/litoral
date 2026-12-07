using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Build de Windows (64 bits) por línea de comandos.
    /// Uso: Unity -batchmode -quit -projectPath game -buildTarget Win64
    ///      -executeMethod Litoral.Editor.WindowsBuild.Build -buildOutput &lt;carpeta&gt;
    /// </summary>
    public static class WindowsBuild
    {
        private const string DefaultOutput = "../builds/windows";

        [MenuItem("Litoral/Build Windows")]
        public static void Build()
        {
            string output = GetArgument("-buildOutput") ?? DefaultOutput;
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("[Litoral] No hay escenas en Build Settings. Correr tools/setup-project.ps1.");
            }

            PlayerConfigurator.Apply();
            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(output, PlayerConfigurator.ProductName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[Litoral] Build Windows: {summary.result}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime}");
            if (summary.result != BuildResult.Succeeded)
            {
                throw new Exception("[Litoral] La build de Windows falló: " + summary.result);
            }
            File.WriteAllText(Path.Combine(output, "version.txt"), PlayerConfigurator.Version);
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
