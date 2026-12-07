using Litoral.Client.Characters;
using Litoral.Simulation.World;
using UnityEngine;

namespace Litoral.Client.Barrio
{
    /// <summary>
    /// Pantalla del barrio de prueba: dónde estás (Ciudad o Cordón), aviso al cruzar el Paso, controles y FPS.
    /// Maneja la captura del mouse: clic para capturarlo, Esc para soltarlo.
    /// </summary>
    public sealed class NeighborhoodHud : MonoBehaviour
    {
        private const float BannerSeconds = 4.5f;

        [SerializeField] private PassMonitor monitor;
        [SerializeField] private KeyboardMouseInput keyboard;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle title;
        private GUIStyle banner;
        private GUIStyle bannerSmall;
        private Texture2D cityColor;
        private Texture2D outsideColor;
        private float fps;

        public bool Hidden { get; set; }

        private void Start() => LockCursor(true);

        private void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            if (Hidden) return;
            if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            keyboard.Active = Cursor.lockState == CursorLockMode.Locked;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Hidden) LockCursor(false);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnGUI()
        {
            if (Hidden) return;
            EnsureStyles();
            bool inCity = monitor.InCity;

            // Dónde estás
            var zone = new GUIStyle(panel);
            zone.normal.background = inCity ? cityColor : outsideColor;
            GUILayout.BeginArea(new Rect(16, 16, 300, 74), zone);
            GUILayout.Label(inCity ? "LA CIUDAD" : "EL CORDÓN", title);
            GUILayout.Label(inCity ? "Con ley: hay policía." : "Sin ley: nadie te protege.", text);
            GUILayout.EndArea();
            GUI.Label(new Rect(Screen.width - 110, 16, 94, 24), $"{fps:0} FPS", text);

            // Aviso al cruzar el Paso
            float since = Time.time - monitor.LastCrossingTime;
            if (since < BannerSeconds)
            {
                float alpha = Mathf.Clamp01((BannerSeconds - since) / 0.8f);
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                bool left = monitor.LastCrossing == PassCrossingKind.LeftCity;
                var area = new Rect(Screen.width / 2f - 330, Screen.height * 0.2f, 660, 110);
                GUI.Box(area, GUIContent.none, panel);
                GUI.Label(new Rect(area.x, area.y + 14, area.width, 50), left ? "SALISTE DE LA CIUDAD" : "ENTRASTE A LA CIUDAD", banner);
                GUI.Label(new Rect(area.x, area.y + 64, area.width, 30),
                    left ? $"Cruzaste {monitor.LastPassName}: estás en el Cordón." : $"Por {monitor.LastPassName}. Acá hay ley y policía.",
                    bannerSmall);
                GUI.color = previous;
            }

            // Controles
            GUILayout.BeginArea(new Rect(16, Screen.height - 176, 440, 160), panel);
            GUILayout.Label("BARRIO DE PRUEBA · H2.1", title);
            GUILayout.Label("WASD moverse · Shift correr · Alt caminar · Espacio saltar", text);
            GUILayout.Label("C agacharse · clic derecho apuntar · Q hombro", text);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                GUILayout.Label("Esc soltar el mouse · F1 robo · F4 volver al barrio", text);
            }
            else
            {
                GUILayout.Label("Clic en la pantalla para jugar", text);
                if (GUILayout.Button("Salir del juego")) CommandLine.Quit();
            }
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            panel.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.72f));
            cityColor = Solid(new Color(0.08f, 0.2f, 0.42f, 0.8f));
            outsideColor = Solid(new Color(0.45f, 0.2f, 0.06f, 0.8f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            title = new GUIStyle(text) { fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            banner = new GUIStyle(text) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            banner.normal.textColor = new Color(1f, 0.62f, 0.25f);
            bannerSmall = new GUIStyle(text) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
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
