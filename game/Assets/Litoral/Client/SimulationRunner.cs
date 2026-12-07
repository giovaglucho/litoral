using System;
using System.Collections;
using System.IO;
using Litoral.Simulation;
using UnityEngine;

namespace Litoral.Client
{
    /// <summary>
    /// Reloj de la simulación en la escena: cada frame le pasa el tiempo real al reloj de tick fijo
    /// y avisa (<see cref="Ticked"/>) una vez por cada tick que hay que simular.
    /// Con "-captura &lt;archivo.png&gt;" en la línea de comandos guarda una captura a los 3 segundos
    /// y cierra el juego (lo usan los scripts de prueba).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class SimulationRunner : MonoBehaviour
    {
        [SerializeField] private int ticksPerSecond = 30;
        [SerializeField] private int maxTicksPerFrame = 8;

        private SimulationClock clock;

        /// <summary>Se dispara una vez por tick, con la duración del tick en segundos.</summary>
        public event Action<float> Ticked;

        public SimulationClock Clock => clock ??= new SimulationClock(ticksPerSecond, maxTicksPerFrame);

        public float InterpolationAlpha => Clock.InterpolationAlpha;

        private void Start()
        {
            string capturePath = CommandLine.Get("-captura");
            if (capturePath != null) StartCoroutine(CaptureAndQuit(capturePath));
        }

        private void Update()
        {
            // deltaTime respeta la grabación de la demo (Time.captureFramerate).
            int ticks = Clock.Advance(Time.deltaTime);
            float duration = (float)Clock.TickDuration;
            for (int i = 0; i < ticks; i++)
            {
                Ticked?.Invoke(duration);
            }
        }

        private IEnumerator CaptureAndQuit(string path)
        {
            yield return new WaitForSecondsRealtime(3f);
            yield return new WaitForEndOfFrame();
            string folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(1f);
            Debug.Log($"[Litoral] Captura guardada: {path} (tick {Clock.CurrentTick})");
            CommandLine.Quit();
        }
    }
}
