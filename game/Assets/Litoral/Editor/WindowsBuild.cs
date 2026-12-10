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
            PoliceDataBuilder.GetOrCreate(); // completa los datos de la policía si cambió la versión (F3 parte C)
            FameDataBuilder.GetOrCreate(); // y los de la fama, los grupos y la visita (F3 parte E)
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
            File.WriteAllText(Path.Combine(output, "Medir FPS.bat"), BenchmarkBatch);
        }

        // Doble clic en otra PC (por ejemplo una notebook): una vuelta de medición a 1920x1080 y abre el resultado.
        private const string BenchmarkBatch =
            "@echo off\r\n" +
            "cd /d \"%~dp0\"\r\n" +
            "echo Midiendo FPS: la camara da una vuelta de 70 segundos. No toques nada.\r\n" +
            "if exist resultado-fps.txt del resultado-fps.txt\r\n" +
            "start /wait \"\" Litoral.exe -benchmark -screen-width 1920 -screen-height 1080 -screen-fullscreen 1\r\n" +
            "if exist resultado-fps.txt (start notepad resultado-fps.txt) else (echo No se genero el resultado. & pause)\r\n";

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
