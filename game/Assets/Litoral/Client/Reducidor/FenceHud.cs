using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Simulation.Fencing;
using UnityEngine;

namespace Litoral.Client.Fencing
{
    /// <summary>
    /// Pantalla del reducidor: cartel sobre el furgón con la distancia, dónde atiende ahora (abajo a la derecha,
    /// junto a lo que llevás encima) y el menú junto a la mesa (vender, juntar la plata con su barra).
    /// </summary>
    public sealed class FenceHud : MonoBehaviour
    {
        private const float LabelDistance = 160f;

        [SerializeField] private FenceController fence;
        [SerializeField] private PlayerCharacter player;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle small;
        private GUIStyle title;
        private GUIStyle key;
        private GUIStyle blocked;
        private GUIStyle label;
        private Texture2D barBack;
        private Texture2D barFill;
        private Texture2D keyBack;
        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || fence.State == null || ModalUi.Open) return;
            EnsureStyles();
            if (view == null) view = Camera.main;
            float distance = Vector3.Distance(player.transform.position, fence.CounterPosition);
            DrawVanLabel(distance);
            DrawWhere(distance);
            if (fence.State.Near) DrawMenu();
        }

        private void DrawVanLabel(float distance)
        {
            if (view == null || distance > LabelDistance || fence.State.Near) return;
            Vector3 screen = view.WorldToScreenPoint(fence.VanPosition + Vector3.up * 2.9f);
            if (screen.z <= 0f) return;
            var rect = new Rect(screen.x - 110, Screen.height - screen.y - 22, 220, 44);
            GUI.Box(rect, GUIContent.none, panel);
            GUI.Label(new Rect(rect.x, rect.y + 2, rect.width, 22), "REDUCIDOR", label);
            GUI.Label(new Rect(rect.x, rect.y + 21, rect.width, 20), $"{distance:0} m", label);
        }

        private void DrawWhere(float distance)
        {
            var rect = new Rect(Screen.width - 376, 184, 360, 32);
            GUI.Box(rect, GUIContent.none, panel);
            GUI.Label(new Rect(rect.x + 12, rect.y + 5, rect.width - 24, 24),
                $"Reducidor: {fence.SpotName} · {distance:0} m", small);
        }

        private void DrawMenu()
        {
            FenceState state = fence.State;
            if (view == null) return;
            Vector3 screen = view.WorldToScreenPoint(fence.CounterPosition + Vector3.up * 1.2f);
            if (screen.z <= 0f) return;
            const float width = 400f;
            bool collecting = state.Collect != null && state.Collect.Active;
            float height = 44f + 2 * 30f + (collecting ? 22f : 0f);
            float x = Mathf.Clamp(screen.x + 60f, 500f, Screen.width - width - 10f);
            float y = Mathf.Clamp(Screen.height - screen.y - height / 2f, 230f, Screen.height - height - 120f);
            GUI.Box(new Rect(x, y, width, height), GUIContent.none, panel);
            GUI.Label(new Rect(x + 12, y + 6, width - 24, 26), "Reducidor", title);
            float row = y + 38f;

            KeyLabel(x + 12, row, FenceController.TradeKey);
            if (fence.CanSell) GUI.Label(new Rect(x + 44, row, width - 56, 26), "Vender botín  ·  abre la mochila", text);
            else GUI.Label(new Rect(x + 44, row, width - 56, 26), "Vender botín  ·  solo como ladrón (mantené P)", blocked);
            row += 30f;

            KeyLabel(x + 12, row, FenceController.CollectKey);
            if (state.TableCash > 0)
            {
                GUI.Label(new Rect(x + 44, row, width - 56, 26),
                    $"Juntar la plata ({FenceController.Money(state.TableCash)})  ·  mantener, quieto", text);
                if (collecting)
                {
                    var bar = new Rect(x + 44, row + 28, width - 60, 10);
                    GUI.DrawTexture(bar, barBack);
                    GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * state.Collect.Progress, bar.height), barFill);
                }
            }
            else
            {
                GUI.Label(new Rect(x + 44, row, width - 56, 26), "Juntar la plata  ·  no hay nada sobre la mesa", blocked);
            }
        }

        private void KeyLabel(float x, float y, KeyCode keyCode)
        {
            GUI.DrawTexture(new Rect(x, y + 2, 24, 22), keyBack);
            GUI.Label(new Rect(x, y + 2, 24, 22), keyCode.ToString(), key);
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            panel.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.78f));
            barBack = Solid(new Color(1f, 1f, 1f, 0.15f));
            barFill = Solid(new Color(0.45f, 0.95f, 0.55f, 1f));
            keyBack = Solid(new Color(1f, 0.62f, 0.25f, 0.95f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            small = new GUIStyle(text) { fontSize = 14 };
            small.normal.textColor = new Color(0.78f, 0.8f, 0.84f);
            blocked = new GUIStyle(text);
            blocked.normal.textColor = new Color(0.6f, 0.62f, 0.66f);
            title = new GUIStyle(text) { fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            label = new GUIStyle(text) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            label.normal.textColor = new Color(1f, 0.75f, 0.4f);
            key = new GUIStyle(text) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            key.normal.textColor = new Color(0.08f, 0.06f, 0.05f);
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
