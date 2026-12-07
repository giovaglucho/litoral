using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Datos del ejecutable de escritorio: nombre, versiÃ³n y ventana inicial.
    /// La versiÃ³n se sube a mano al cerrar cada hito.
    /// </summary>
    public static class PlayerConfigurator
    {
        public const string ProductName = "Litoral";
        public const string Version = "0.13.0-h3.1-prueba";

        public static void Apply()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "Litoral";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            Debug.Log($"[Litoral] Ejecutable: {ProductName} {Version}, ventana 1280x720.");
        }
    }
}
