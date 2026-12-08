using UnityEngine;

namespace Litoral.Client.Options
{
    /// <summary>
    /// Opciones del jugador (menú de Esc → Opciones). Se guardan en la PC (PlayerPrefs) y valen para todas las partidas.
    /// </summary>
    public static class GameOptions
    {
        public const float MinSensitivity = 0.5f;
        public const float MaxSensitivity = 2f;

        /// <summary>Tecla del barrido en la mochila: mantenerla y pasar el mouse por encima pasa los objetos.</summary>
        public const KeyCode SweepKey = KeyCode.G;

        private const string InvertKey = "opciones.invertir";
        private const string SensitivityKey = "opciones.sensibilidad";
        private const string QuickKey = "opciones.unclic";
        private const string TestKey = "opciones.pruebas";

        private static bool loaded;
        private static bool invertY;
        private static float sensitivity = 1f;
        private static bool quickTransfer;
        private static bool testTools;

        /// <summary>Invertir el mouse (eje vertical): subir el mouse mira para abajo.</summary>
        public static bool InvertY
        {
            get { Load(); return invertY; }
            set { Load(); invertY = value; PlayerPrefs.SetInt(InvertKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Multiplica la sensibilidad de fábrica (de la mitad al doble).</summary>
        public static float Sensitivity
        {
            get { Load(); return sensitivity; }
            set
            {
                Load();
                sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Pasar objetos con un clic (si no, con doble clic).</summary>
        public static bool QuickTransfer
        {
            get { Load(); return quickTransfer; }
            set { Load(); quickTransfer = value; PlayerPrefs.SetInt(QuickKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Herramientas de prueba: doble clic en el mapa te lleva ahí y V vuela.</summary>
        public static bool TestTools
        {
            get { Load(); return testTools; }
            set { Load(); testTools = value; PlayerPrefs.SetInt(TestKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            invertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            quickTransfer = PlayerPrefs.GetInt(QuickKey, 0) == 1;
            testTools = PlayerPrefs.GetInt(TestKey, 0) == 1;
            if (CommandLine.Has("-modo-prueba")) testTools = true;
            // Para las demos grabadas: arrancar con el mouse invertido sin tocar lo guardado.
            if (CommandLine.Has("-invertir-mouse")) invertY = true;
        }
    }
}
