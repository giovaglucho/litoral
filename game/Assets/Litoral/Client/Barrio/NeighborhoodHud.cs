using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Fame;
using Litoral.Client.Police;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Client.Roles;
using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Barrio
{
    /// <summary>
    /// Pantalla del barrio de prueba: dónde estás (Ciudad o Cordón) y con qué rol, avisos,
    /// barra del pasamontañas, controles y FPS.
    /// Maneja la captura del mouse: clic para capturarlo, Esc para soltarlo.
    /// </summary>
    public sealed class NeighborhoodHud : MonoBehaviour
    {
        private const float BannerSeconds = 4.5f;

        [SerializeField] private PassMonitor monitor;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private FenceController fence;
        [SerializeField] private FameController fame;
        [SerializeField] private PoliceController police;
        [SerializeField] private CustodyController custody;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle title;
        private GUIStyle banner;
        private GUIStyle bannerSmall;
        private GUIStyle bannerGood;
        private GUIStyle bannerBad;
        private GUIStyle bannerFame;
        private Texture2D cityColor;
        private Texture2D outsideColor;
        private Texture2D robberColor;
        private Texture2D barBack;
        private Texture2D barFill;
        private float fps;
        private bool wasModal;

        public bool Hidden { get; set; }

        private void Start() => LockCursor(true);

        private void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            if (Hidden) return;
            // Con una ventana abierta (mochila, mueble, reducidor) el mouse queda suelto y el personaje quieto.
            if (ModalUi.Open)
            {
                if (Cursor.lockState == CursorLockMode.Locked) LockCursor(false);
                keyboard.Active = false;
                wasModal = true;
                return;
            }
            if (wasModal)
            {
                wasModal = false;
                LockCursor(true);
                keyboard.Active = true;
                return;
            }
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
            PlayerRole role = roles.Role;
            CityRole current = role?.Role ?? (monitor.InCity ? CityRole.Neighbor : CityRole.None);

            // Dónde estás y con qué rol
            var zone = new GUIStyle(panel);
            zone.normal.background = current == CityRole.Robber ? robberColor : current == CityRole.Neighbor ? cityColor : outsideColor;
            GUILayout.BeginArea(new Rect(16, 16, 470, 74), zone);
            switch (current)
            {
                case CityRole.Robber:
                    GUILayout.Label("LA CIUDAD · LADRÓN", title);
                    GUILayout.Label("La policía te puede dañar. Dejás de serlo solo saliendo.", text);
                    break;
                case CityRole.Neighbor:
                    GUILayout.Label("LA CIUDAD · VECINO", title);
                    GUILayout.Label("A cara descubierta: no podés robar ni usar armas.", text);
                    break;
                default:
                    GUILayout.Label("EL CORDÓN · SIN ROL", title);
                    GUILayout.Label("Sin ley: nadie te protege.", text);
                    break;
            }
            GUILayout.EndArea();
            GUI.Label(new Rect(Screen.width - 110, 16, 94, 24), $"{fps:0} FPS", text);

            // Avisos (cruzar el Paso, cambiar de rol, el golpe): se muestra el más reciente
            float messageTime = roles.MessageTime;
            string messageTitle = roles.MessageTitle;
            string messageText = roles.MessageText;
            GUIStyle titleStyle = banner;
            if (heist != null && heist.MessageTime >= messageTime)
            {
                messageTime = heist.MessageTime;
                messageTitle = heist.MessageTitle;
                messageText = heist.MessageText;
                titleStyle = heist.MessageGood ? bannerGood : bannerBad;
            }
            if (fence != null && fence.MessageTime >= messageTime)
            {
                messageTime = fence.MessageTime;
                messageTitle = fence.MessageTitle;
                messageText = fence.MessageText;
                titleStyle = fence.MessageGood ? bannerGood : bannerBad;
            }
            if (police != null && police.MessageTime >= messageTime)
            {
                messageTime = police.MessageTime;
                messageTitle = police.MessageTitle;
                messageText = police.MessageText;
                titleStyle = police.MessageGood ? bannerGood : bannerBad;
            }
            if (custody != null && custody.MessageTime >= messageTime)
            {
                messageTime = custody.MessageTime;
                messageTitle = custody.MessageTitle;
                messageText = custody.MessageText;
                titleStyle = custody.MessageGood ? bannerGood : bannerBad;
            }
            if (fame != null && fame.MessageTime >= messageTime)
            {
                messageTime = fame.MessageTime;
                messageTitle = fame.MessageTitle;
                messageText = fame.MessageText;
                titleStyle = bannerFame;
            }
            float since = Time.time - messageTime;
            if (since < BannerSeconds)
            {
                float alpha = Mathf.Clamp01((BannerSeconds - since) / 0.8f);
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                // Con una ventana abierta, el aviso va abajo para no tapar las grillas.
                float top = ModalUi.Open ? Screen.height - 126f : Mathf.Max(190f, Screen.height * 0.2f);
                var area = new Rect(Screen.width / 2f - 380, top, 760, 110);
                GUI.Box(area, GUIContent.none, panel);
                GUI.Label(new Rect(area.x, area.y + 14, area.width, 50), messageTitle, titleStyle);
                GUI.Label(new Rect(area.x, area.y + 64, area.width, 30), messageText, bannerSmall);
                GUI.color = previous;
            }

            // Barra del pasamontañas
            if (role != null && role.MaskInProgress)
            {
                var area = new Rect(Screen.width / 2f - 200, Screen.height * 0.68f, 400, 62);
                GUI.Box(area, GUIContent.none, panel);
                GUI.Label(new Rect(area.x + 14, area.y + 6, area.width - 28, 24),
                    role.MaskOn ? "Sacándote el pasamontañas…" : "Poniéndote el pasamontañas…", text);
                var bar = new Rect(area.x + 14, area.y + 36, area.width - 28, 12);
                GUI.DrawTexture(bar, barBack);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * role.MaskProgress, bar.height), barFill);
            }

            // Controles
            if (ModalUi.Open) return;
            GUILayout.BeginArea(new Rect(16, Screen.height - 249, 470, 233), panel);
            GUILayout.Label("BARRIO DE PRUEBA · H2.7", title);
            GUILayout.Label("WASD moverse · Shift correr · Alt caminar · Espacio saltar", text);
            GUILayout.Label("C agacharse · clic derecho apuntar · Q hombro", text);
            GUILayout.Label("P (mantener, quieto) pasamontañas · X (mantener) rendirse", text);
            GUILayout.Label("E / F (mantener, quieto) acciones del menú junto al objeto", text);
            GUILayout.Label("Tab mochila · reducidor en un furgón · fama: abajo al centro", text);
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
            robberColor = Solid(new Color(0.5f, 0.06f, 0.06f, 0.85f));
            barBack = Solid(new Color(1f, 1f, 1f, 0.15f));
            barFill = Solid(new Color(1f, 0.62f, 0.25f, 1f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            title = new GUIStyle(text) { fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            banner = new GUIStyle(text) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            banner.normal.textColor = new Color(1f, 0.62f, 0.25f);
            bannerSmall = new GUIStyle(text) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            bannerGood = new GUIStyle(banner);
            bannerGood.normal.textColor = new Color(0.45f, 0.95f, 0.55f);
            bannerBad = new GUIStyle(banner);
            bannerBad.normal.textColor = new Color(1f, 0.35f, 0.28f);
            bannerFame = new GUIStyle(banner);
            bannerFame.normal.textColor = new Color(1f, 0.84f, 0.3f);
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
