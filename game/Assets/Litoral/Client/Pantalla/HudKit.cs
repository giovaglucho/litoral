using System.Collections.Generic;
using UnityEngine;

namespace Litoral.Client.Interface
{
    /// <summary>
    /// Estilo común de la pantalla de juego (GDD §17, maqueta aprobada): paneles oscuros translúcidos con esquinas
    /// redondeadas, naranja de atardecer y celeste, letras Archivo y Archivo Narrow.
    /// Todo se dibuja sobre una pantalla virtual de 900 px de alto (<see cref="Begin"/>), así se ve igual en cualquier resolución.
    /// </summary>
    public static class HudKit
    {
        public const float VirtualHeight = 900f;

        public static readonly Color Ink = new Color32(20, 18, 24, 184);
        public static readonly Color InkSoft = new Color32(20, 18, 24, 140);
        public static readonly Color InkSolid = new Color32(20, 18, 24, 235);
        public static readonly Color Cream = new Color32(244, 241, 234, 255);
        public static readonly Color CreamDim = new Color32(244, 241, 234, 150);
        public static readonly Color Orange = new Color32(242, 161, 74, 255);
        public static readonly Color Sky = new Color32(124, 196, 232, 255);
        public static readonly Color Red = new Color32(216, 85, 58, 255);
        public static readonly Color AlarmRed = new Color32(150, 34, 28, 225);
        public static readonly Color Green = new Color32(107, 212, 138, 255);
        public static readonly Color GoodBack = new Color32(26, 84, 52, 225);
        public static readonly Color FameBack = new Color32(120, 72, 18, 230);
        public static readonly Color Blue = new Color32(47, 111, 176, 255);
        public static readonly Color Brown = new Color32(139, 90, 50, 255);
        public static readonly Color Dark = new Color32(27, 26, 32, 255);

        private static Font archivo;
        private static Font narrow;
        private static readonly Dictionary<long, GUIStyle> styles = new Dictionary<long, GUIStyle>();
        private static readonly Dictionary<long, GUIStyle> boxes = new Dictionary<long, GUIStyle>();
        private static readonly Dictionary<Color, Texture2D> solids = new Dictionary<Color, Texture2D>();
        private static GUIStyle shadowStyle;

        /// <summary>Escala del frame actual (pantalla real / virtual).</summary>
        public static float Scale { get; private set; } = 1f;
        /// <summary>Ancho y alto de la pantalla virtual.</summary>
        public static float W { get; private set; } = 1600f;
        public static float H { get; private set; } = VirtualHeight;

        /// <summary>Al empezar cada OnGUI: escala todo a la pantalla virtual.</summary>
        public static void Begin()
        {
            Scale = Mathf.Max(0.5f, Screen.height / VirtualHeight);
            W = Screen.width / Scale;
            H = Screen.height / Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        }

        public static Font Archivo => archivo != null ? archivo : archivo = Resources.Load<Font>("Archivo");
        public static Font Narrow => narrow != null ? narrow : narrow = Resources.Load<Font>("ArchivoNarrow");

        /// <summary>Estilo de texto: tamaño, negrita, angosta (Narrow) y alineación; el color se pasa al dibujar.</summary>
        public static GUIStyle Text(int size, bool bold = false, bool narrowFont = false,
            TextAnchor align = TextAnchor.UpperLeft, bool wrap = false)
        {
            long key = size | (bold ? 1L << 16 : 0) | (narrowFont ? 1L << 17 : 0) | ((long)align << 18) | (wrap ? 1L << 24 : 0);
            if (styles.TryGetValue(key, out GUIStyle style)) return style;
            style = new GUIStyle(GUI.skin.label)
            {
                font = narrowFont ? Narrow : Archivo,
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align,
                wordWrap = wrap,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                clipping = TextClipping.Overflow,
            };
            style.normal.textColor = Color.white;
            styles[key] = style;
            return style;
        }

        public static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text, style);
            GUI.contentColor = previous;
        }

        /// <summary>Texto con sombra corta (sobre la escena, sin panel).</summary>
        public static void Shadowed(Rect rect, string text, GUIStyle style, Color color)
        {
            Label(new Rect(rect.x + 1, rect.y + 1.5f, rect.width, rect.height), text, style, new Color(0f, 0f, 0f, 0.8f * color.a));
            Label(rect, text, style, color);
        }

        /// <summary>Alto de un texto con salto de línea en ese ancho (cuenta las líneas palabra por palabra:
        /// CalcHeight de Unity se queda corto con estas fuentes).</summary>
        public static float Height(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            var single = new GUIStyle(style) { wordWrap = false };
            float line = single.CalcSize(new GUIContent("Ág")).y;
            int lines = 0;
            foreach (string paragraph in text.Split('\n'))
            {
                lines++;
                string current = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string attempt = current.Length == 0 ? word : current + " " + word;
                    if (current.Length > 0 && single.CalcSize(new GUIContent(attempt)).x > width - 2f)
                    {
                        lines++;
                        current = word;
                    }
                    else current = attempt;
                }
            }
            return lines * line;
        }
        public static float Width(string text, GUIStyle style) => style.CalcSize(new GUIContent(text)).x;

        /// <summary>Panel con esquinas redondeadas.</summary>
        public static void Panel(Rect rect, Color color, int radius = 10)
        {
            if (color.a <= 0f) return;
            GUI.Box(rect, GUIContent.none, Box(color, radius));
        }

        public static void Fill(Rect rect, Color color)
        {
            if (color.a <= 0f) return;
            GUI.DrawTexture(rect, Solid(color));
        }

        /// <summary>Barra con fondo, redondeada.</summary>
        public static void Bar(Rect rect, float progress, Color fill, Color back)
        {
            int radius = Mathf.Max(1, Mathf.FloorToInt(rect.height / 2f));
            Panel(rect, back, radius);
            float width = rect.width * Mathf.Clamp01(progress);
            if (width >= 1f) Panel(new Rect(rect.x, rect.y, Mathf.Max(width, rect.height), rect.height), fill, radius);
        }

        /// <summary>Una tecla (chip claro con la letra oscura, o al revés).</summary>
        public static void Key(Rect rect, string key, bool light)
        {
            Panel(rect, light ? Cream : Dark, 4);
            Label(rect, key, Text(12, true, true, TextAnchor.MiddleCenter), light ? Dark : Cream);
        }

        public static Texture2D Solid(Color color)
        {
            if (solids.TryGetValue(color, out Texture2D texture) && texture != null) return texture;
            texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            solids[color] = texture;
            return texture;
        }

        private static GUIStyle Box(Color color, int radius)
        {
            Color32 c = color;
            long key = ((long)c.r << 32) | ((long)c.g << 24) | ((long)c.b << 16) | ((long)c.a << 8) | (long)radius;
            if (boxes.TryGetValue(key, out GUIStyle style) && style.normal.background != null) return style;
            int size = radius * 2 + 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Distancia a la esquina redondeada más cercana (antialias de 1 px).
                    float dx = Mathf.Max(0f, Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (size - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (size - r)));
                    float inside = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * inside));
                }
            }
            texture.Apply();
            style = new GUIStyle
            {
                border = new RectOffset(radius, radius, radius, radius),
                padding = new RectOffset(0, 0, 0, 0),
            };
            style.normal.background = texture;
            boxes[key] = style;
            return style;
        }

        /// <summary>Plata: "$ 21.800".</summary>
        public static string Money(int amount) => Litoral.Client.Robo.RobberyController.Money(amount);
    }
}
