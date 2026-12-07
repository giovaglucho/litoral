using System;
using UnityEngine;

namespace Litoral.Client
{
    /// <summary>Argumentos de línea de comandos y salida del juego.</summary>
    public static class CommandLine
    {
        /// <summary>Valor que sigue a <paramref name="name"/>, o null si no está.</summary>
        public static string Get(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
