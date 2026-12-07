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

        public float JumpSpeed;
        public float Gravity;
        public float MaxFallSpeed;
        public float GroundStickSpeed;

        public float StandingHeight;
        public float CrouchingHeight;
    }
}
