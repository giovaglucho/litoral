using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// Prueba de red de F1: con "-servidor" la build corre como servidor (sin ventana, con "-batchmode -nographics"); con
    /// "-conectar host:puerto" se conecta como jugador (y con "-titere guion" lo maneja un guion); con "-entrar" muestra
    /// la pantalla de entrada (nombre y servidor). Sin eso, el juego sigue igual que siempre, solo.
    /// </summary>
    public static class NetBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (CommandLine.Has("-servidor")) new GameObject("Red (servidor)").AddComponent<NetServerHost>();
            else if (CommandLine.Get("-conectar") != null || CommandLine.Has("-entrar")) new GameObject("Red (cliente)").AddComponent<NetClientHost>();
        }

        public static int Port
        {
            get
            {
                string text = CommandLine.Get("-puerto");
                return int.TryParse(text, out int port) ? port : Litoral.Net.NetProtocol.DefaultPort;
            }
        }

        /// <summary>
        /// Segundos del contador del sistema, iguales en todas las ventanas de la misma PC (para medir demoras). Se lee
        /// directo de Windows: el Stopwatch de Unity cuenta desde que arrancó cada programa.
        /// </summary>
        public static double Now
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if (QueryPerformanceCounter(out long count) && QueryPerformanceFrequency(out long frequency) && frequency > 0)
                    return count / (double)frequency;
#endif
                return System.DateTime.UtcNow.Ticks / 1e7;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool QueryPerformanceCounter(out long count);

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool QueryPerformanceFrequency(out long frequency);
#endif
    }
}
