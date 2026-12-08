namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// Números de diseño del movimiento a pie. Vienen de un asset de datos; acá no hay valores por defecto.
    /// Velocidades en m/s, aceleraciones en m/s², giros en grados/s, alturas en metros.
    /// </summary>
    public sealed class MovementTuning
    {
        public float WalkSpeed;
        public float JogSpeed;
        public float SprintSpeed;
        public float CrouchSpeed;
        public float AimWalkSpeed;

        public float GroundAcceleration;
        public float GroundDeceleration;
        public float AirAcceleration;
        public float TurnSpeed;

        /// <summary>Correr (Shift) solo vale si se va hasta este ángulo de donde mira la cámara. 0 = para cualquier lado.</summary>
        public float SprintMaxAngle;
        /// <summary>Velocidad yendo hacia la cámara (para atrás), como fracción del paso. 0 = igual que adelante.</summary>
        public float BackwardFactor;
        /// <summary>m/s² al arrancar agachado (arranque pesado). 0 = igual que parado.</summary>
        public float CrouchAcceleration;
        /// <summary>Arrancando casi quieto hacia otro lado, primero gira el cuerpo en el lugar a esta velocidad (grados/s). 0 = no.</summary>
        public float TurnInPlaceSpeed;
        /// <summary>Gira en el lugar mientras le falten más de estos grados para mirar hacia donde va.</summary>
        public float TurnInPlaceAngle;
        /// <summary>Por debajo de esta velocidad (m/s) cuenta como "casi quieto".</summary>
        public float TurnInPlaceBelowSpeed;

        public float JumpSpeed;
        public float Gravity;
        public float MaxFallSpeed;
        public float GroundStickSpeed;

        public float StandingHeight;
        public float CrouchingHeight;
    }
}
