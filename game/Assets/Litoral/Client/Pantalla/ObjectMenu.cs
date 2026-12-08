using UnityEngine;

namespace Litoral.Client.Interface
{
    /// <summary>
    /// H2.8: el menú chico junto al objeto (GDD §17), con el estilo de la maqueta: panel oscuro, título angosto,
    /// una fila por acción con su tecla (la principal en chip claro) y la barra de la acción en curso.
    /// Se dibuja dentro de la pantalla virtual de <see cref="HudKit"/>.
    /// </summary>
    public static class ObjectMenu
    {
        public const float Width = 420f;
        private const float RowHeight = 34f;
        private const float ReasonHeight = 22f;

        /// <summary>
        /// Coloca el menú al lado del punto de la pantalla (en píxeles reales) y dibuja el fondo y el título.
        /// <paramref name="blocked"/>: cuántas opciones no se pueden usar (cada una lleva su motivo en una línea más).
        /// </summary>
        public static Rect Open(Vector3 screenPoint, string title, int rows, int blocked = 0)
        {
            float s = HudKit.Scale;
            float height = 48f + rows * RowHeight + blocked * ReasonHeight + 8f;
            float x = screenPoint.x / s + 60f;
            float y = (Screen.height - screenPoint.y) / s - height / 2f;
            // Sin tapar el minimapa (izquierda), el objetivo (derecha) ni lo de abajo; el centro queda para la mira.
            x = Mathf.Clamp(x, 260f, HudKit.W - Width - 410f);
            y = Mathf.Clamp(y, 150f, HudKit.H - height - 200f);
            var rect = new Rect(x, y, Width, height);
            LastFrame = Time.frameCount;
            HudKit.Frame(rect, Color.clear, 10, HudKit.InkSolid);
            HudKit.Label(new Rect(x + 18f, y + 14f, Width - 36f, 20f), title.ToUpperInvariant(), HudKit.Text(18, true, true), HudKit.Orange);
            return rect;
        }

        /// <summary>Último cuadro en que se dibujó algún menú (para medir el área en calma y en acción).</summary>
        public static int LastFrame { get; private set; } = -100;

        /// <summary>Primera fila del menú.</summary>
        public static float FirstRow(Rect menu) => menu.y + 44f;

        /// <summary>
        /// Una acción: tecla, nombre y detalle. Si no se puede usar queda en gris, con el motivo debajo (nunca se esconde, §9.5).
        /// La que está en curso queda resaltada: su barra es la única, abajo al centro (§9.4). Devuelve dónde va la próxima.
        /// </summary>
        public static float Row(Rect menu, float y, string key, bool main, string label, string detail, bool enabled, float progress = -1f)
        {
            float height = RowHeight + (enabled ? 0f : ReasonHeight);
            if (progress >= 0f) HudKit.Panel(new Rect(menu.x + 8f, y - 2f, menu.width - 16f, height), new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.22f), 6);
            HudKit.Key(new Rect(menu.x + 18f, y + 3f, 26f, 26f), key, main && enabled);
            GUIStyle name = HudKit.Text(18, true, false, TextAnchor.MiddleLeft);
            GUIStyle small = HudKit.Text(16, false, false, TextAnchor.MiddleLeft);
            float nameWidth = HudKit.Width(label, name);
            HudKit.Label(new Rect(menu.x + 56f, y, nameWidth + 4f, 32f), label, name, enabled ? HudKit.Cream : HudKit.CreamDim);
            if (!string.IsNullOrEmpty(detail))
            {
                if (enabled)
                    HudKit.Label(new Rect(menu.x + 56f + nameWidth + 12f, y, menu.width - nameWidth - 80f, 32f), detail, small, HudKit.CreamDim);
                else
                    HudKit.Label(new Rect(menu.x + 56f, y + 28f, menu.width - 72f, 22f), detail, small, new Color32(232, 200, 170, 210));
            }
            return y + height;
        }
    }
}
