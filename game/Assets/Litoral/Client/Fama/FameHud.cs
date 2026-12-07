using Litoral.Client.Barrio;
using Litoral.Client.Inventory;
using Litoral.Simulation.Fame;
using UnityEngine;

namespace Litoral.Client.Fame
{
    /// <summary>
    /// H2.5: abajo al centro (GDD §17), el modo (solo / grupo), el nivel de fama en 5 casillas,
    /// cuánto falta para el próximo y qué da el nivel actual.
    /// </summary>
    public sealed class FameHud : MonoBehaviour
    {
        [SerializeField] private FameController fame;
        [SerializeField] private NeighborhoodHud hud;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle small;
        private GUIStyle title;
        private Texture2D boxOff;
        private Texture2D boxOn;
        private Texture2D barBack;
        private Texture2D barFill;

        private void OnGUI()
        {
            if (fame.State == null || ModalUi.Open || (hud != null && hud.Hidden)) return;
            EnsureStyles();

            // Entre el panel de controles (izquierda) y el de "encima" (derecha).
            float gapStart = 496f;
            float gapEnd = Screen.width - 386f;
            float width = Mathf.Min(440f, gapEnd - gapStart);
            if (width < 260f) return;
            float height = 92f;
            var area = new Rect((gapStart + gapEnd - width) / 2f, Screen.height - height - 16f, width, height);
            GUI.Box(area, GUIContent.none, panel);

            FameState state = fame.State;
            string mode = state.Solo ? "SOLO" : "GRUPO";
            GUI.Label(new Rect(area.x + 12, area.y + 6, 200, 24), $"{mode} · FAMA {state.Level}/{FameTuning.MaxLevel}", title);

            // Cinco casillas
            float boxSize = 20f;
            float boxesX = area.xMax - 12 - FameTuning.MaxLevel * (boxSize + 4f) + 4f;
            for (int i = 0; i < FameTuning.MaxLevel; i++)
            {
                GUI.DrawTexture(new Rect(boxesX + i * (boxSize + 4f), area.y + 9, boxSize, boxSize),
                    i < state.Level ? boxOn : boxOff);
            }

            var bar = new Rect(area.x + 12, area.y + 38, area.width - 24, 8);
            GUI.DrawTexture(bar, barBack);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * fame.Progress, bar.height), barFill);

            string line = fame.RobberInCity
                ? fame.Bonuses()
                : "Se gana siendo ladrón en la Ciudad (se pierde al salir o caer).";
            GUI.Label(new Rect(area.x + 12, area.y + 52, area.width - 24, 34), line, small);
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box);
            panel.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.72f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            small = new GUIStyle(text) { fontSize = 13, wordWrap = true };
            title = new GUIStyle(text) { fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(1f, 0.84f, 0.3f);
            boxOff = Solid(new Color(1f, 1f, 1f, 0.15f));
            boxOn = Solid(new Color(1f, 0.84f, 0.3f, 1f));
            barBack = Solid(new Color(1f, 1f, 1f, 0.15f));
            barFill = Solid(new Color(1f, 0.84f, 0.3f, 0.85f));
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
