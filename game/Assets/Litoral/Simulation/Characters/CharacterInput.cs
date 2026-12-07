namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// Lo que el jugador pide en un tick. Es todo lo que viaja por la red para mover a un personaje.
    /// Las teclas "Pressed" valen solo en el tick en que se apretaron.
    /// </summary>
    public struct CharacterInput
    {
        /// <summary>Movimiento lateral pedido, de -1 (izquierda) a 1 (derecha), relativo a la cámara.</summary>
        public float MoveRight;

        /// <summary>Movimiento pedido, de -1 (atrás) a 1 (adelante), relativo a la cámara.</summary>
        public float MoveForward;

        /// <summary>Rumbo de la cámara en grados (0 = +Z).</summary>
        public float LookYaw;

        /// <summary>Inclinación de la cámara en grados (positivo = mirar abajo).</summary>
        public float LookPitch;

        /// <summary>Correr (mantener).</summary>
        public bool Sprint;

        /// <summary>Caminar despacio (mantener).</summary>
        public bool Walk;

        /// <summary>Apuntar (mantener): el personaje mira hacia la cámara y se mueve despacio.</summary>
        public bool Aim;

        /// <summary>Saltar (se apretó en este tick).</summary>
        public bool JumpPressed;

        /// <summary>Agacharse o pararse (se apretó en este tick).</summary>
        public bool CrouchPressed;
    }
}
