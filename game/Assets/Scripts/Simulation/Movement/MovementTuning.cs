namespace Litoral.Simulation.Movement
{
    /// <summary>
    /// Valores de diseño del movimiento a pie. No tiene valores por defecto:
    /// vienen de un asset de datos (cliente) o de la configuración del servidor.
    /// Velocidades en m/s, aceleraciones en m/s², alturas en metros.
    /// </summary>
    public sealed class MovementTuning
    {
        public float WalkSpeed { get; set; }
        public float RunSpeed { get; set; }
        public float CrouchSpeed { get; set; }
        public float GroundAcceleration { get; set; }

        /// <summary>Fracción de la aceleración que se tiene en el aire (0 a 1).</summary>
        public float AirControl { get; set; }

        public float JumpSpeed { get; set; }
        public float Gravity { get; set; }

        /// <summary>Velocidad hacia abajo que se mantiene en el piso para no "flotar" en bajadas.</summary>
        public float GroundStickSpeed { get; set; }

        public float StandingHeight { get; set; }
        public float CrouchingHeight { get; set; }
    }
}
