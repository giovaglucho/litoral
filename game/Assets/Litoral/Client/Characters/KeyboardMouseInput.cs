using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Lee teclado y mouse cada frame y guarda las teclas apretadas hasta el próximo tick.
    /// WASD mover · Shift correr · Alt caminar · C o Ctrl agacharse · Espacio saltar · clic derecho apuntar.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class KeyboardMouseInput : MonoBehaviour, ICharacterInputSource
    {
        private bool jumpLatched;
        private bool crouchLatched;

        /// <summary>Si es false (por ejemplo, con el mouse suelto), no se leen órdenes.</summary>
        public bool Active { get; set; } = true;

        /// <summary>Si es true, el personaje no se mueve aunque el mouse esté capturado (por ejemplo, esposado).</summary>
        public bool Frozen { get; set; }

        private void Update()
        {
            if (!Active) return;
            if (Input.GetKeyDown(KeyCode.Space)) jumpLatched = true;
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl)) crouchLatched = true;
        }

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            var input = new CharacterInput { LookYaw = lookYaw, LookPitch = lookPitch };
            if (Active && !Frozen)
            {
                input.MoveRight = Axis(KeyCode.D, KeyCode.A);
                input.MoveForward = Axis(KeyCode.W, KeyCode.S);
                input.Sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                input.Walk = Input.GetKey(KeyCode.LeftAlt);
                input.Aim = Input.GetMouseButton(1);
                input.JumpPressed = jumpLatched;
                input.CrouchPressed = crouchLatched;
            }

            jumpLatched = false;
            crouchLatched = false;
            return input;
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
    }
}
