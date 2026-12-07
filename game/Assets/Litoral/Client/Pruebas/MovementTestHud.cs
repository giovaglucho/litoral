using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Cartel de la prueba de movimiento: controles, datos del personaje y FPS.
    /// Maneja la captura del mouse: clic para capturarlo, Esc para soltarlo.
    /// </summary>
    public sealed class MovementTestHud : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private KeyboardMouseInput keyboard;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle title;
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
            CharacterState state = character.State;

            GUILayout.BeginArea(new Rect(16, 16, 420, 150), panel);
            GUILayout.Label("PRUEBA DE MOVIMIENTO", title);
            GUILayout.Label($"Velocidad: {state.HorizontalSpeed:0.0} m/s · {GaitName(state)}", text);
            GUILayout.Label($"{(state.Grounded ? "En el piso" : "En el aire")} · hombro {(shoulderCamera.RightShoulder ? "derecho" : "izquierdo")}", text);
            GUILayout.Label($"{fps:0} FPS", text);
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(16, Screen.height - 196, 420, 180), panel);
            GUILayout.Label("CONTROLES", title);
            GUILayout.Label("WASD moverse (trota) · Shift correr · Alt caminar", text);
            GUILayout.Label("C o Ctrl agacharse · Espacio saltar", text);
            GUILayout.Label("Mouse mirar · clic derecho apuntar · Q hombro", text);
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

        private static string GaitName(CharacterState state)
        {
            switch (state.Gait)
            {
                case Gait.Walk: return "caminando";
                case Gait.Jog: return "trotando";
                case Gait.Sprint: return "corriendo";
                case Gait.Crouch: return "agachado";
                case Gait.AimWalk: return "apuntando";
                default: return state.Stance == Stance.Crouching ? "agachado" : state.Aiming ? "apuntando" : "quieto";
            }
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            var background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.09f, 0.72f));
            background.Apply();
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            panel.normal.background = background;
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            title = new GUIStyle(text) { fontSize = 13, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(1f, 0.62f, 0.25f); // naranja de atardecer (maqueta)
        }
    }
}
