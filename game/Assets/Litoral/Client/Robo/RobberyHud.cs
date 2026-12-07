using Litoral.Client.Characters;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Robo
{
    /// <summary>
    /// Pantalla de la prueba de robo: avisos grandes arriba, estado del golpe a la derecha,
    /// acción con barra abajo al centro, controles abajo a la izquierda y el resultado al final.
    /// Maneja la captura del mouse: clic para capturarlo, Esc para soltarlo.
    /// </summary>
    public sealed class RobberyHud : MonoBehaviour
    {
        private const float NoticeSeconds = 3.5f;

        [SerializeField] private RobberyController controller;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;

        private static readonly Color Orange = new Color(1f, 0.62f, 0.25f);
        private static readonly Color Sky = new Color(0.45f, 0.78f, 1f);
        private static readonly Color Bad = new Color(1f, 0.38f, 0.32f);

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle title;
        private GUIStyle big;
        private GUIStyle result;
        private Texture2D white;
        private string notice;
        private bool noticeGood;
        private float noticeTime = -100f;

        public bool Hidden { get; set; }

        private void OnEnable() => controller.Notice += OnNotice;
        private void OnDisable() => controller.Notice -= OnNotice;

        private void OnNotice(string message, bool good)
        {
            notice = message;
            noticeGood = good;
            noticeTime = Time.time;
        }

        private void Start()
        {
            if (!Hidden) LockCursor(true);
        }

        private void Update()
        {
            if (Hidden) return;
            if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            bool arrested = controller.State.Outcome == RobberyOutcome.Arrested;
            keyboard.Active = Cursor.lockState == CursorLockMode.Locked && !arrested;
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
            EnsureStyles();
            RobberyState s = controller.State;
            RobberyTuning t = controller.Tuning;

            DrawNotice();
            DrawStatus(s);
            DrawAction(s, t);
            DrawResult(s);
            if (!Hidden) DrawControls();
        }

        private void DrawNotice()
        {
            float age = Time.time - noticeTime;
            if (notice == null || age > NoticeSeconds) return;
            float alpha = Mathf.Clamp01((NoticeSeconds - age) / 0.6f);
            var rect = new Rect(Screen.width * 0.5f - 380, 40, 760, 64);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Box(rect, GUIContent.none, panel);
            big.normal.textColor = noticeGood ? Sky : Orange;
            GUI.Label(rect, notice, big);
            GUI.color = Color.white;
        }

        private void DrawStatus(RobberyState s)
        {
            GUILayout.BeginArea(new Rect(Screen.width - 356, 16, 340, 178), panel);
            GUILayout.Label("GOLPE AL KIOSCO", title);
            Line("Alarma", AlarmText(s), s.Alarm == AlarmState.Disabled || s.Alarm == AlarmState.Armed);
            Line("Empleado", EmployeeText(s), s.Employee != EmployeeState.Alerted);
            Line("Policía", PoliceText(s), s.Police == PoliceState.None);
            Line("Botín", RobberyController.Money(s.Loot), true);
            GUILayout.EndArea();
        }

        private void Line(string label, string value, bool good)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, text, GUILayout.Width(92));
            Color previous = text.normal.textColor;
            text.normal.textColor = good ? previous : Bad;
            GUILayout.Label(value, text);
            text.normal.textColor = previous;
            GUILayout.EndHorizontal();
        }

        private static string AlarmText(RobberyState s)
        {
            switch (s.Alarm)
            {
                case AlarmState.Armed: return "activa";
                case AlarmState.Countdown: return $"suena en {Mathf.CeilToInt(s.AlarmCountdown)} s";
                case AlarmState.Ringing: return "¡sonando!";
                default: return "apagada";
            }
        }

        private static string EmployeeText(RobberyState s)
        {
            switch (s.Employee)
            {
                case EmployeeState.HandsUp: return "manos arriba";
                case EmployeeState.Alerted: return "¡avisó!";
                default: return "atendiendo";
            }
        }

        private static string PoliceText(RobberyState s)
        {
            switch (s.Police)
            {
                case PoliceState.Dispatched: return $"en camino ({Mathf.CeilToInt(s.PoliceEta)} s)";
                case PoliceState.OnScene: return "¡en la escena!";
                default: return "sin aviso";
            }
        }

        private void DrawAction(RobberyState s, RobberyTuning t)
        {
            if (s.Outcome != RobberyOutcome.InProgress) return;
            string hint = null;
            float progress = -1f;
            HoldAction action = s.AvailableAction;
            if (action != null)
            {
                string what = action == s.Panel ? "manipular el panel de alarma" : "abrir la caja registradora";
                hint = action.Active ? (action == s.Panel ? "Manipulando el panel..." : "Abriendo la caja...")
                    : $"Mantené E: {what} ({action.Duration:0} s, sin moverte)";
                progress = action.Progress;
            }
            else if (s.ThiefInside && s.Employee == EmployeeState.Calm)
            {
                float left = Mathf.Max(0f, t.EmployeeReactionSeconds - s.SinceThiefEntered);
                hint = $"¡Clic derecho: apuntale al empleado! ({left:0.0} s)";
            }
            else if (s.Loot > 0 && s.ThiefInside)
            {
                hint = "¡Salí y alejate!";
            }
            else if (s.Loot > 0)
            {
                hint = "Alejate del kiosco sin que te alcance la policía";
            }
            if (hint == null) return;

            var rect = new Rect(Screen.width * 0.5f - 300, Screen.height - 150, 600, progress >= 0f ? 74 : 46);
            GUI.Box(rect, GUIContent.none, panel);
            GUI.Label(new Rect(rect.x, rect.y + 8, rect.width, 30), hint, result);
            if (progress >= 0f)
            {
                var bar = new Rect(rect.x + 20, rect.y + 46, rect.width - 40, 12);
                GUI.color = new Color(1f, 1f, 1f, 0.15f);
                GUI.DrawTexture(bar, white);
                GUI.color = Orange;
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * progress, bar.height), white);
                GUI.color = Color.white;
            }
        }

        private void DrawResult(RobberyState s)
        {
            if (s.Outcome == RobberyOutcome.InProgress) return;
            var rect = new Rect(Screen.width * 0.5f - 260, Screen.height * 0.5f - 90, 520, 180);
            GUI.Box(rect, GUIContent.none, panel);
            bool escaped = s.Outcome == RobberyOutcome.Escaped;
            big.normal.textColor = escaped ? Sky : Bad;
            GUI.Label(new Rect(rect.x, rect.y + 16, rect.width, 50), escaped ? "¡TE ESCAPASTE!" : "TE AGARRARON", big);
            string detail = escaped
                ? $"Te llevaste {RobberyController.Money(s.Loot)}"
                : $"Secuestraron tu botín: {RobberyController.Money(s.LootLost)}";
            GUI.Label(new Rect(rect.x, rect.y + 76, rect.width, 30), detail, result);
            GUI.Label(new Rect(rect.x, rect.y + 120, rect.width, 30), "R: otra vez", result);
        }

        private void DrawControls()
        {
            GUILayout.BeginArea(new Rect(16, Screen.height - 206, 430, 190), panel);
            GUILayout.Label("PRUEBA DE ROBO", title);
            GUILayout.Label("WASD moverse · Shift correr · clic derecho apuntar", text);
            GUILayout.Label("E (mantener) panel de alarma y caja", text);
            GUILayout.Label("R empezar de nuevo · F2 esquina · F3 pista", text);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                GUILayout.Label("Esc soltar el mouse", text);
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
            var background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.09f, 0.78f));
            background.Apply();
            white = Texture2D.whiteTexture;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            panel.normal.background = background;
            text = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            title = new GUIStyle(text) { fontSize = 13, fontStyle = FontStyle.Bold };
            title.normal.textColor = Orange;
            big = new GUIStyle(text) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            result = new GUIStyle(text) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        }
    }
}
