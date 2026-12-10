using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using UnityEngine;

namespace Litoral.Client.Options
{
    /// <summary>
    /// Menú de Esc: Seguir / Opciones / Salir del juego. Suelta el mouse pero no pausa (el juego es online):
    /// el mundo sigue andando detrás. Esc de nuevo o "Seguir" vuelve a capturar el mouse.
    /// Opciones: invertir el mouse, sensibilidad, pasar objetos con un clic y la tecla del barrido (G).
    /// </summary>
    [DefaultExecutionOrder(-50)] // antes que la mochila: el Esc que cierra una ventana no abre el menú
    public sealed class GameMenu : MonoBehaviour
    {
        private enum Page { Main, Options, Controls }

        [Tooltip("La misión guiada (se saltea o se empieza de nuevo desde Opciones)")]
        [SerializeField] private Litoral.Client.Missions.MissionController mission;

        private Page page;
        private bool dragging;

        /// <summary>Oculta el menú (los modos de prueba F1 lo apagan).</summary>
        public bool Hidden { get; set; }

        public static bool IsOpen => ModalUi.Menu;

        /// <summary>Opción que el mouse tiene encima (para las demos grabadas, que no mueven el mouse real).</summary>
        public static string Highlight { get; set; }

        private void Start()
        {
            if (CommandLine.Has("-abrir-opciones")) OpenMenu(true);
        }

        private void Update()
        {
            if (Hidden || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (IsOpen)
            {
                if (page != Page.Main) page = Page.Main;
                else CloseMenu();
            }
            else if (!ModalUi.Windows && !ModalUi.Overlay && !ModalUi.Panel)
            {
                OpenMenu(false);
            }
        }

        private void OnDisable() => ModalUi.Menu = false;

        public void OpenMenu(bool options)
        {
            page = options ? Page.Options : Page.Main;
            ModalUi.Menu = true;
        }

        public void CloseMenu()
        {
            ModalUi.Menu = false;
            dragging = false;
            Highlight = null;
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (Hidden || !IsOpen) return;
            GUI.depth = -10;
            HudKit.Begin();
            HudKit.Fill(new Rect(0, 0, HudKit.W, HudKit.H), new Color(0.04f, 0.04f, 0.06f, 0.55f));
            if (page == Page.Main) DrawMain();
            else if (page == Page.Controls) DrawControls();
            else DrawOptions();
            HudKit.Shadowed(new Rect(0, HudKit.H - 46f, HudKit.W, 20f), "Esc seguir jugando · el juego no se pausa",
                HudKit.Text(13, false, true, TextAnchor.MiddleCenter), HudKit.CreamDim);
        }

        private void DrawMain()
        {
            // F3 parte E: en grupo, "Dejar el grupo" antes de salir.
            var crew = Litoral.Client.Red.CrewController.Instance;
            bool group = crew != null && crew.InGroup;
            float extra = group ? 54f : 0f;
            var rect = new Rect((HudKit.W - 340f) / 2f, HudKit.H / 2f - 175f - extra / 2f, 340f, 324f + extra);
            HudKit.Panel(rect, HudKit.InkSolid, 14);
            HudKit.Label(new Rect(rect.x, rect.y + 22f, rect.width, 30f), "LITORAL", HudKit.Text(26, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, rect.y + 54f, rect.width, 18f), "MENÚ", HudKit.Text(12, true, true, TextAnchor.MiddleCenter), HudKit.Orange);
            float y = rect.y + 92f;
            if (Button(new Rect(rect.x + 30f, y, rect.width - 60f, 44f), "Seguir", true)) CloseMenu();
            if (Button(new Rect(rect.x + 30f, y + 54f, rect.width - 60f, 44f), "Opciones", false)) page = Page.Options;
            if (Button(new Rect(rect.x + 30f, y + 108f, rect.width - 60f, 44f), "Controles", false)) page = Page.Controls;
            if (group && Button(new Rect(rect.x + 30f, y + 162f, rect.width - 60f, 44f), "Dejar el grupo", false))
            {
                crew.Leave();
                CloseMenu();
            }
            if (Button(new Rect(rect.x + 30f, y + 162f + extra, rect.width - 60f, 44f), "Salir del juego", false)) CommandLine.Quit();
        }

        /// <summary>Los controles (antes, un panel fijo en la pantalla de juego: ahora viven acá, §9.9).</summary>
        private void DrawControls()
        {
            string[,] keys =
            {
                { "W A S D", "Moverse" }, { "Shift", "Correr (solo hacia adelante)" }, { "Alt", "Caminar" }, { "Espacio", "Saltar" },
                { "C", "Agacharse" }, { "Clic derecho", "Apuntar" }, { "Q", "Cambiar de hombro" },
                { "P (mantener)", "Pasamontañas, quieto" }, { "Rueda", "Elegir acción junto al objeto" }, { "E", "Usar la acción elegida" }, { "X (mantener)", "Rendirse / bajar las manos" },
                { "Tab", "Mochila" }, { "M", "Mapa" }, { "K", "Códex" }, { "Esc", "Menú" },
            };
            int rows = keys.GetLength(0);
            var rect = new Rect((HudKit.W - 560f) / 2f, HudKit.H / 2f - 300f, 560f, 92f + rows * 32f + 20f);
            HudKit.Panel(rect, HudKit.InkSolid, 14);
            HudKit.Label(new Rect(rect.x + 30f, rect.y + 24f, 400f, 30f), "CONTROLES", HudKit.Text(24, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x + 30f, rect.y + 56f, 480f, 18f), "Pruebas: F1 robo · F4 volver al barrio", HudKit.Text(16, false, true), HudKit.CreamDim);
            float y = rect.y + 92f;
            GUIStyle key = HudKit.Text(16, true, true, TextAnchor.MiddleRight);
            GUIStyle what = HudKit.Text(18, false, false, TextAnchor.MiddleLeft);
            for (int i = 0; i < rows; i++)
            {
                HudKit.Label(new Rect(rect.x + 30f, y, 160f, 28f), keys[i, 0], key, HudKit.Orange);
                HudKit.Label(new Rect(rect.x + 210f, y, 320f, 28f), keys[i, 1], what, HudKit.Cream);
                y += 32f;
            }
            if (Button(new Rect(rect.x + rect.width - 170f, rect.yMax + 14f, 170f, 40f), "Volver", true)) page = Page.Main;
        }

        private void DrawOptions()
        {
            float extra = mission != null ? 78f : 0f;
            var rect = new Rect((HudKit.W - 560f) / 2f, HudKit.H / 2f - 280f - extra / 2f, 560f, 530f + extra);
            HudKit.Panel(rect, HudKit.InkSolid, 14);
            HudKit.Label(new Rect(rect.x + 30f, rect.y + 24f, 400f, 30f), "OPCIONES", HudKit.Text(24, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x + 30f, rect.y + 56f, 480f, 18f), "Se guardan en esta PC", HudKit.Text(12, false, true), HudKit.CreamDim);

            float x = rect.x + 30f;
            float width = rect.width - 60f;
            float y = rect.y + 92f;

            Section(new Rect(x, y, width, 16f), "MOUSE");
            y += 24f;
            if (Toggle(new Rect(x, y, width, 46f), "Invertir el mouse", "Eje vertical: subir el mouse mira para abajo", GameOptions.InvertY))
                GameOptions.InvertY = !GameOptions.InvertY;
            y += 54f;
            Slider(new Rect(x, y, width, 46f), "Sensibilidad");
            y += 66f;

            Section(new Rect(x, y, width, 16f), "MOCHILA");
            y += 24f;
            if (Toggle(new Rect(x, y, width, 46f), "Pasar objetos con un clic", GameOptions.QuickTransfer ? "Un clic pasa el objeto al otro lado" : "Apagado: se pasan con doble clic", GameOptions.QuickTransfer))
                GameOptions.QuickTransfer = !GameOptions.QuickTransfer;
            y += 54f;
            Row(new Rect(x, y, width, 46f), "Barrido", "Mantené G y pasá el mouse por encima de los objetos");
            HudKit.Key(new Rect(x + width - 44f, y + 11f, 30f, 24f), "G", true);
            y += 66f;

            Section(new Rect(x, y, width, 16f), "PRUEBAS");
            y += 24f;
            if (Toggle(new Rect(x, y, width, 46f), "Herramientas de prueba", GameOptions.TestTools ? "Doble clic en el mapa (M) te lleva ahí · V vuela" : "Apagado: se juega normal", GameOptions.TestTools))
                GameOptions.TestTools = !GameOptions.TestTools;
            y += 66f;

            if (mission != null)
            {
                Section(new Rect(x, y, width, 16f), "MISIÓN GUIADA");
                y += 24f;
                bool on = mission.Active;
                if (Toggle(new Rect(x, y, width, 46f), "Vida nueva", on ? $"En curso, paso {mission.State.Step + 1} de {mission.StepCount} · apagala para saltearla" : "Apagada: prendela para empezarla de nuevo", on))
                {
                    if (on) mission.Skip();
                    else mission.Restart();
                }
            }

            if (Button(new Rect(rect.x + rect.width - 170f, rect.yMax + 14f, 170f, 40f), "Volver", true)) page = Page.Main;
        }

        // ------------------------------------------------------------------ controles

        private static void Section(Rect rect, string text) =>
            HudKit.Label(rect, text, HudKit.Text(12, true, true), HudKit.Orange);

        private static void Row(Rect rect, string title, string detail)
        {
            HudKit.Panel(rect, new Color32(255, 255, 255, 14), 8);
            HudKit.Label(new Rect(rect.x + 14f, rect.y + 6f, rect.width - 120f, 20f), title, HudKit.Text(16, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x + 14f, rect.y + 26f, rect.width - 120f, 16f), detail, HudKit.Text(12, false, true), HudKit.CreamDim);
        }

        private static bool Hot(Rect rect, string name) =>
            rect.Contains(Event.current.mousePosition) || (Highlight != null && Highlight == name);

        private static bool Clicked(Rect rect)
        {
            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !rect.Contains(e.mousePosition)) return false;
            e.Use();
            return true;
        }

        private static bool Button(Rect rect, string text, bool primary)
        {
            bool hot = Hot(rect, text);
            Color back = primary ? HudKit.Orange : new Color32(255, 255, 255, 26);
            if (hot) back = primary ? new Color32(255, 186, 110, 255) : new Color32(255, 255, 255, 52);
            HudKit.Panel(rect, back, 8);
            HudKit.Label(rect, text, HudKit.Text(17, true, false, TextAnchor.MiddleCenter), primary ? HudKit.Dark : HudKit.Cream);
            return Clicked(rect);
        }

        private static bool Toggle(Rect rect, string title, string detail, bool on)
        {
            bool hot = Hot(rect, title);
            Row(rect, title, detail);
            if (hot) HudKit.Panel(rect, new Color32(255, 255, 255, 14), 8);
            var track = new Rect(rect.xMax - 66f, rect.y + 12f, 50f, 24f);
            HudKit.Panel(track, on ? HudKit.Green : new Color32(255, 255, 255, 40), 12);
            HudKit.Panel(new Rect(on ? track.xMax - 22f : track.x + 2f, track.y + 2f, 20f, 20f), HudKit.Cream, 10);
            HudKit.Label(new Rect(track.x - 44f, track.y, 38f, 24f), on ? "Sí" : "No",
                HudKit.Text(13, true, true, TextAnchor.MiddleRight), on ? HudKit.Green : HudKit.CreamDim);
            return Clicked(rect);
        }

        private void Slider(Rect rect, string title)
        {
            float value = GameOptions.Sensitivity;
            Row(rect, title, "De la mitad al doble · " + Multiplier(value));
            var track = new Rect(rect.xMax - 230f, rect.y + 20f, 200f, 6f);
            float t = Mathf.InverseLerp(GameOptions.MinSensitivity, GameOptions.MaxSensitivity, value);
            HudKit.Bar(track, t, HudKit.Orange, new Color32(255, 255, 255, 40));
            // marca del valor de fábrica (×1)
            float one = Mathf.InverseLerp(GameOptions.MinSensitivity, GameOptions.MaxSensitivity, 1f);
            HudKit.Fill(new Rect(track.x + track.width * one - 1f, track.y - 6f, 2f, 18f), HudKit.CreamDim);
            HudKit.Panel(new Rect(track.x + track.width * t - 9f, track.center.y - 9f, 18f, 18f), HudKit.Cream, 9);

            Event e = Event.current;
            var grab = new Rect(track.x - 10f, rect.y, track.width + 20f, rect.height);
            if (e.type == EventType.MouseDown && e.button == 0 && grab.Contains(e.mousePosition)) { dragging = true; e.Use(); }
            if (e.type == EventType.MouseUp) dragging = false;
            if (dragging && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Used))
            {
                float pick = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                // de a 0,1 para que sea fácil volver al ×1
                float wanted = Mathf.Round(Mathf.Lerp(GameOptions.MinSensitivity, GameOptions.MaxSensitivity, pick) * 10f) / 10f;
                if (!Mathf.Approximately(wanted, value)) GameOptions.Sensitivity = wanted;
            }
        }

        private static string Multiplier(float value) => "×" + value.ToString("0.0").Replace('.', ',');
    }
}
