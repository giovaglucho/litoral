using Litoral.Simulation.Movement;
using UnityEngine;

namespace Litoral.Client.Player
{
    /// <summary>
    /// Cartel de la prueba de movimiento: controles, estado del personaje y FPS.
    /// </summary>
    public sealed class MovementHud : MonoBehaviour
    {
        [SerializeField] private ThirdPersonController player;

        private GUIStyle style;
        private float smoothedDelta;

        public void Configure(ThirdPersonController target)
        {
            player = target;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            smoothedDelta = smoothedDelta <= 0f ? delta : Mathf.Lerp(smoothedDelta, delta, 0.05f);
        }

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.UpperLeft, richText = true };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            CharacterMotor motor = player.Motor;
            string state = motor == null ? "" :
                !player.IsGrounded ? "en el aire" :
                motor.Stance == Stance.Crouching ? "agachado" :
                motor.IsRunning ? "corriendo" :
                motor.HorizontalSpeed > 0.1f ? "caminando" : "quieto";
            string mouse = Cursor.lockState == CursorLockMode.Locked
                ? "Esc: soltar el mouse"
                : "<b>Hacé clic en el juego para mover la cámara</b>";

            string text =
                "<b>Litoral · Prueba H1.2 · Movimiento</b>\n" +
                "WASD / flechas: moverse · Shift: correr · Espacio: saltar\n" +
                "C (mantener): agacharse · Q: cambiar de hombro\n" +
                mouse + "\n" +
                $"Estado: {state} · {(motor != null ? motor.HorizontalSpeed : 0f):0.0} m/s · {(smoothedDelta > 0f ? 1f / smoothedDelta : 0f):0} FPS";
            GUI.Box(new Rect(12, 12, 520, 122), text, style);
        }
    }
}
