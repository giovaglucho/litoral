using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// Estado de movimiento de un personaje. Lo modifica solo <see cref="CharacterMovementSystem"/>.
    /// </summary>
    public sealed class CharacterState
    {
        public Vec3 Position;
        public Vec3 Velocity;

        /// <summary>Hacia dónde mira el cuerpo, en grados.</summary>
        public float FacingYaw;

        public Stance Stance = Stance.Standing;
        public Gait Gait = Gait.Still;
        public bool Grounded;
        public bool Aiming;

        /// <summary>Segundos seguidos en el aire.</summary>
        public float AirTime;

        // Eventos del tick: se limpian al empezar el tick siguiente.
        public bool JustJumped;
        public bool JustLanded;

        public float HorizontalSpeed => Velocity.HorizontalLength;
    }
}
