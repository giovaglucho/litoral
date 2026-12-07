using Litoral.Simulation;
using UnityEngine;

namespace Litoral.Client
{
    /// <summary>
    /// Conecta la presentación con la simulación: cada frame le pasa el tiempo
    /// transcurrido al reloj de tick fijo. Por ahora solo muestra el contador
    /// en pantalla para comprobar que la build web corre la simulación.
    /// </summary>
    public sealed class SimulationRunner : MonoBehaviour
    {
        [SerializeField] private int ticksPerSecond = 30;
        [SerializeField] private int maxTicksPerFrame = 8;

        private SimulationClock clock;
        private GUIStyle labelStyle;

        public SimulationClock Clock => clock;

        private void Awake()
        {
            clock = new SimulationClock(ticksPerSecond, maxTicksPerFrame);
        }

        private void Update()
        {
            clock.Advance(Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 28 };
                labelStyle.normal.textColor = Color.white;
            }

            GUI.Label(new Rect(24, 24, 900, 40), "Litoral · H0 · build web funcionando", labelStyle);
            GUI.Label(new Rect(24, 64, 900, 40),
                $"Ticks de simulación: {clock.CurrentTick}  ({clock.TicksPerSecond} Hz)", labelStyle);
        }
    }
}
