using System;
using System.Collections;
using System.IO;
using Litoral.Simulation;
using UnityEngine;

namespace Litoral.Client
{
    /// <summary>
    /// Conecta la presentación con la simulación: cada frame le pasa el tiempo
    /// transcurrido al reloj de tick fijo. En H0 muestra una pantalla de arranque
    /// para comprobar que la build de escritorio corre la simulación.
    /// Esc cierra el juego. Con "-captura &lt;archivo.png&gt;" en la línea de comandos
    /// guarda una captura a los 3 segundos y se cierra (lo usan los scripts de prueba).
    /// </summary>
    public sealed class SimulationRunner : MonoBehaviour
    {
        [SerializeField] private int ticksPerSecond = 30;
        [SerializeField] private int maxTicksPerFrame = 8;

        private SimulationClock clock;
        private GUIStyle titleStyle;
        private GUIStyle textStyle;

        public SimulationClock Clock => clock;

        private void Awake()
        {
            clock = new SimulationClock(ticksPerSecond, maxTicksPerFrame);
        }

        private void Start()
        {
            string capturePath = GetArgument("-captura");
            if (capturePath != null) StartCoroutine(CaptureAndQuit(capturePath));
        }

        private void Update()
        {
            clock.Advance(Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                Quit();
            }

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold };
                titleStyle.normal.textColor = Color.white;
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 26 };
                textStyle.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
            }

            GUI.Label(new Rect(48, 40, 1200, 80), "Litoral", titleStyle);
            GUI.Label(new Rect(48, 120, 1200, 40), $"Versión {Application.version} · escritorio (Windows)", textStyle);
            GUI.Label(new Rect(48, 170, 1200, 40),
                $"Simulación: tick {clock.CurrentTick} ({clock.TicksPerSecond} por segundo)", textStyle);
            GUI.Label(new Rect(48, 220, 1200, 40), "Esc para salir", textStyle);
        }

        private IEnumerator CaptureAndQuit(string path)
        {
            yield return new WaitForSecondsRealtime(3f);
            yield return new WaitForEndOfFrame();
            string folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(1f);
            Debug.Log($"[Litoral] Captura guardada: {path} (tick {clock.CurrentTick})");
            Quit();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
