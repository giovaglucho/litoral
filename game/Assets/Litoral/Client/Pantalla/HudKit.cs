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
        /// <summary>Fondo de los paneles de la pantalla de juego: oscuro al 80 % (§9.7).</summary>
        public static readonly Color Card = new Color32(20, 18, 24, 204);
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
            if (Event.current != null && Event.current.type == EventType.Repaint && Time.frameCount != measuredFrame)
            {
                // Cuadro nuevo: cierra la cuenta del anterior y empieza otra.
                int used = 0;
                if (MaskRequest != null) SaveMask();
                for (int i = 0; i < covered.Length; i++)
                {
                    if (covered[i]) used++;
                    covered[i] = false;
                }
                LastArea = used / (float)covered.Length;
                measuredFrame = Time.frameCount;
            }
        }

        // ------------------------------------------------------------------ medición del área (docs/direccion-de-arte.md §9.2)

        private const int CellsX = 480, CellsY = 270;
        private static readonly bool[] covered = new bool[CellsX * CellsY];
        private static int measuredFrame = -1;

        /// <summary>Parte de la pantalla (0 a 1) que tapó el HUD en el cuadro anterior: paneles y textos sueltos.</summary>
        public static float LastArea { get; private set; }

        /// <summary>Si no es null, en el próximo cuadro guarda en ese PNG lo que tapó el HUD (blanco) y se vacía.</summary>
        public static string MaskRequest { get; set; }

        private static void SaveMask()
        {
            var texture = new Texture2D(CellsX, CellsY, TextureFormat.RGB24, false);
            for (int y = 0; y < CellsY; y++)
                for (int x = 0; x < CellsX; x++)
                    texture.SetPixel(x, CellsY - 1 - y, covered[y * CellsX + x] ? Color.white : Color.black);
            texture.Apply();
            System.IO.File.WriteAllBytes(MaskRequest, texture.EncodeToPNG());
            Object.Destroy(texture);
            Debug.Log($"[HUD] Máscara del área guardada en {MaskRequest}");
            MaskRequest = null;
        }

        /// <summary>Marca como tapado lo que ocupa este rectángulo (en coordenadas de GUI, con grupos y escala).</summary>
        private static void Cover(Rect rect)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            // Las dos esquinas por separado: GUIToScreenRect corre la posición pero no escala el tamaño con GUI.matrix.
            Vector2 min = GUIUtility.GUIToScreenPoint(rect.min);
            Vector2 max = GUIUtility.GUIToScreenPoint(rect.max);
            Rect screen = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
            int x0 = Mathf.Clamp(Mathf.FloorToInt(screen.xMin / Screen.width * CellsX), 0, CellsX);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(screen.xMax / Screen.width * CellsX), 0, CellsX);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(screen.yMin / Screen.height * CellsY), 0, CellsY);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(screen.yMax / Screen.height * CellsY), 0, CellsY);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    covered[y * CellsX + x] = true;
        }

        /// <summary>Lo que ocupa de verdad un texto dentro de su rectángulo (según la alineación).</summary>
        private static Rect TextBounds(Rect rect, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return Rect.zero;
            if (style.wordWrap) return new Rect(rect.x, rect.y, rect.width, Mathf.Min(rect.height, Height(text, style, rect.width)));
            Vector2 size = style.CalcSize(new GUIContent(text));
            float w = Mathf.Min(size.x, rect.width + 400f), h = size.y;
            float x = rect.x, y = rect.y;
            switch (style.alignment)
            {
                case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: x = rect.center.x - w / 2f; break;
                case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: x = rect.xMax - w; break;
            }
            switch (style.alignment)
            {
                case TextAnchor.MiddleLeft: case TextAnchor.MiddleCenter: case TextAnchor.MiddleRight: y = rect.center.y - h / 2f; break;
                case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight: y = rect.yMax - h; break;
            }
            return new Rect(x, y, w, h);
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
            if (color.a > 0.05f) Cover(TextBounds(rect, text, style));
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
            Cover(rect);
            GUI.Box(rect, GUIContent.none, Box(color, radius));
        }

        /// <summary>Panel de la pantalla de juego (§9.7): oscuro al 80 %, borde crema de 2 px y, si se pide,
        /// una franja de color con función arriba (rojo policía y peligro, naranja ladrón y plata, celeste navegar).</summary>
        public static void Frame(Rect rect, Color accent, int radius = 10, Color? back = null)
        {
            Panel(rect, back ?? Card, radius);
            if (accent.a > 0f) Panel(new Rect(rect.x, rect.y, rect.width, 6f), accent, Mathf.Min(3, radius));
            GUI.Box(rect, GUIContent.none, Ring(new Color(Cream.r, Cream.g, Cream.b, 0.85f), radius, 2));
        }

        public static void Fill(Rect rect, Color color)
        {
            if (color.a <= 0f) return;
            Cover(rect);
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
            Label(rect, key, Text(16, true, true, TextAnchor.MiddleCenter), light ? Dark : Cream);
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

        /// <summary>Un borde redondeado (sin relleno) para dibujar con GUI.Box. El radio tiene que ser mayor que el grosor.</summary>
        public static GUIStyle RingStyle(Color color, int radius, int thickness) => Ring(color, Mathf.Max(radius, thickness + 1), thickness);

        /// <summary>Solo el borde redondeado, de <paramref name="thickness"/> píxeles.</summary>
        private static GUIStyle Ring(Color color, int radius, int thickness)
        {
            Color32 c = color;
            long key = (1L << 50) | ((long)thickness << 40) | ((long)c.r << 32) | ((long)c.g << 24) | ((long)c.b << 16) | ((long)c.a << 8) | (long)radius;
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
                    float dx = Mathf.Max(0f, Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (size - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (size - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Distancia al borde de afuera, contada también por los lados rectos.
                    float edge = Mathf.Min(Mathf.Min(x + 0.5f, size - x - 0.5f), Mathf.Min(y + 0.5f, size - y - 0.5f));
                    float fromOutside = dx > 0f && dy > 0f ? r - d : Mathf.Min(edge, r - d);
                    float outer = Mathf.Clamp01(fromOutside + 0.5f);
                    float inner = Mathf.Clamp01(fromOutside - thickness + 0.5f);
                    texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * (outer - inner)));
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
        public static string Money(int amount) =>
            "$ " + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", ".");
    }
}
