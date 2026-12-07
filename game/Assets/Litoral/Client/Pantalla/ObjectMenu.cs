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
        public const float Width = 400f;
        private const float RowHeight = 32f;
        private const float BarHeight = 14f;

        /// <summary>Coloca el menú al lado del punto de la pantalla (en píxeles reales) y dibuja el fondo y el título.</summary>
        public static Rect Open(Vector3 screenPoint, string title, int rows, bool withBar)
        {
            float s = HudKit.Scale;
            float height = 46f + rows * RowHeight + (withBar ? BarHeight : 0f) + 8f;
            float x = screenPoint.x / s + 60f;
            float y = (Screen.height - screenPoint.y) / s - height / 2f;
            // Sin tapar el minimapa y la ayuda (izquierda), los datos del golpe (derecha) ni lo de abajo.
            x = Mathf.Clamp(x, 290f, HudKit.W - Width - 390f);
            y = Mathf.Clamp(y, 150f, HudKit.H - height - 190f);
            var rect = new Rect(x, y, Width, height);
            HudKit.Panel(rect, HudKit.InkSolid);
            HudKit.Label(new Rect(x + 16f, y + 14f, Width - 32f, 18f), title.ToUpperInvariant(), HudKit.Text(13, true, true), HudKit.Orange);
            return rect;
        }

        /// <summary>Primera fila del menú.</summary>
        public static float FirstRow(Rect menu) => menu.y + 42f;

        /// <summary>Una acción: tecla, nombre y detalle (o por qué no se puede). Devuelve dónde va la próxima.</summary>
        public static float Row(Rect menu, float y, string key, bool main, string label, string detail, bool enabled, float progress = -1f)
        {
            HudKit.Key(new Rect(menu.x + 16f, y + 2f, 26f, 24f), key, main && enabled);
            GUIStyle name = HudKit.Text(15, true, false, TextAnchor.MiddleLeft);
            GUIStyle small = HudKit.Text(13, false, false, TextAnchor.MiddleLeft);
            float nameWidth = HudKit.Width(label, name);
            Color ink = enabled ? HudKit.Cream : HudKit.CreamDim;
            HudKit.Label(new Rect(menu.x + 54f, y, nameWidth + 4f, 28f), label, name, ink);
            if (!string.IsNullOrEmpty(detail))
                HudKit.Label(new Rect(menu.x + 54f + nameWidth + 10f, y, menu.width - nameWidth - 80f, 28f), detail, small,
                    enabled ? HudKit.CreamDim : new Color(0.85f, 0.55f, 0.45f, 0.9f));
            y += RowHeight;
            if (progress >= 0f)
            {
                HudKit.Bar(new Rect(menu.x + 54f, y - 2f, menu.width - 70f, 6f), progress, HudKit.Orange, new Color(1f, 1f, 1f, 0.15f));
                y += BarHeight;
            }
            return y;
        }
    }
}
