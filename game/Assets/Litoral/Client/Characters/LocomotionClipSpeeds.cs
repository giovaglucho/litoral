using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Cuántos metros por segundo avanza el modelo en cada animación de desplazamiento.
    /// Lo completa el script de editor que arma el personaje (midiendo las animaciones).
    /// </summary>
    public sealed class LocomotionClipSpeeds : MonoBehaviour
    {
        public float Walk = 1.4f;
        public float Jog = 3.5f;
        public float Sprint = 6f;
        public float Crouch = 1.2f;
    }
}
