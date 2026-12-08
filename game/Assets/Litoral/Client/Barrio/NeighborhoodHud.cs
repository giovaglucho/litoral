using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using UnityEngine;

namespace Litoral.Client.Barrio
{
    /// <summary>
    /// Captura del mouse en el barrio de prueba: clic para capturarlo, Esc abre el menú (y lo suelta);
    /// con una ventana abierta (mochila, mueble, reducidor) queda suelto y el personaje quieto.
    /// Desde H2.8 la pantalla la dibuja <see cref="Litoral.Client.Interface.GameHud"/>.
    /// </summary>
    public sealed class NeighborhoodHud : MonoBehaviour
    {
        [SerializeField] private KeyboardMouseInput keyboard;

        private bool wasModal;

        /// <summary>Oculta toda la pantalla de juego (lo usan los modos de prueba F1).</summary>
        public bool Hidden { get; set; }

        private void Start() => LockCursor(true);

        private void Update()
        {
            if (Hidden) return;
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
            // Esc abre el menú (Opciones/GameMenu), que cuenta como ventana abierta.
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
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
    }
}
