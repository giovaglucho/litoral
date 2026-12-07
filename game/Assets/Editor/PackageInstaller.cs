using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;

namespace Litoral.Editor
{
    /// <summary>
    /// Instala los paquetes base del proyecto desde línea de comandos.
    /// Uso: Unity -batchmode -projectPath game -executeMethod Litoral.Editor.PackageInstaller.Run
    /// (sin -quit: el método cierra Unity cuando termina la instalación).
    /// Sin versión explícita, Unity elige la versión que corresponde a este editor.
    /// </summary>
    public static class PackageInstaller
    {
        private static readonly string[] RequiredPackages =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.test-framework",
        };

        private static AddAndRemoveRequest request;

        public static void Run()
        {
            Console.WriteLine("[Litoral] Instalando paquetes: " + string.Join(", ", RequiredPackages));
            request = UnityEditor.PackageManager.Client.AddAndRemove(RequiredPackages, null);
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (request == null || !request.IsCompleted) return;

            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                Console.WriteLine("[Litoral] Paquetes instalados.");
                EditorApplication.Exit(0);
            }
            else
            {
                Console.WriteLine("[Litoral] ERROR instalando paquetes: " + request.Error?.message);
                EditorApplication.Exit(1);
            }
        }
    }
}
