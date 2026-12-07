using System.Collections.Generic;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Prueba H1.1 (descartable): mide los FPS en cada vuelta del recorrido y
    /// muestra el resultado en pantalla y en la consola del navegador.
    /// </summary>
    public sealed class FrameRateMeter : MonoBehaviour
    {
        [SerializeField] private BenchmarkFlythrough flythrough;
        [SerializeField] private float warmupSeconds = 3f;

        private readonly List<float> frameTimes = new List<float>(8192);
        private float sinceStart;
        private float smoothedDelta;
        private int lastLap;
        private string lastResult = "Midiendo la primera vuelta…";
        private GUIStyle style;

        public void Configure(BenchmarkFlythrough source)
        {
            flythrough = source;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            smoothedDelta = smoothedDelta <= 0f ? delta : Mathf.Lerp(smoothedDelta, delta, 0.05f);
            sinceStart += delta;
            if (sinceStart > warmupSeconds) frameTimes.Add(delta);

            if (flythrough != null && flythrough.CompletedLaps != lastLap)
            {
                lastLap = flythrough.CompletedLaps;
                Summarize();
                frameTimes.Clear();
            }
        }

        private void Summarize()
        {
            if (frameTimes.Count == 0) return;

            float total = 0f;
            foreach (float t in frameTimes) total += t;
            frameTimes.Sort((a, b) => b.CompareTo(a)); // más lentos primero

            int worstCount = Mathf.Max(1, frameTimes.Count / 100);
            float worstTotal = 0f;
            for (int i = 0; i < worstCount; i++) worstTotal += frameTimes[i];

            float average = frameTimes.Count / total;
            float minimum = 1f / frameTimes[0];
            float onePercentLow = worstCount / worstTotal;

            lastResult = $"Vuelta {lastLap}: promedio {average:0} FPS · mínimo {minimum:0} · 1% más lento {onePercentLow:0}";
            Debug.Log($"[Litoral] {lastResult} · {Screen.width}x{Screen.height} · {SystemInfo.graphicsDeviceName}");
        }

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.UpperLeft, richText = true };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            float fps = smoothedDelta > 0f ? 1f / smoothedDelta : 0f;
            string text =
                "<b>Litoral · Prueba H1.1 · Costanera</b>\n" +
                $"FPS: <b>{fps:0}</b>  ({smoothedDelta * 1000f:0.0} ms)\n" +
                $"Resolución: {Screen.width}×{Screen.height}\n" +
                $"GPU: {ShortGpuName()}\n" +
                $"Vuelta {lastLap + 1}: {(flythrough != null ? flythrough.LapProgress * 100f : 0f):0}%\n" +
                lastResult;
            GUI.Box(new Rect(12, 12, 560, 168), text, style);
        }

        private static string ShortGpuName()
        {
            // En el navegador llega como "ANGLE (Marca, Modelo (0x...) Direct3D11 ...)": queda solo el modelo.
            string name = SystemInfo.graphicsDeviceName;
            int comma = name.IndexOf(", ");
            if (name.StartsWith("ANGLE (") && comma > 0) name = name.Substring(comma + 2);
            int extra = name.IndexOf(" (0x");
            if (extra > 0) name = name.Substring(0, extra);
            return name.Length > 48 ? name.Substring(0, 48) : name;
        }
    }
}
