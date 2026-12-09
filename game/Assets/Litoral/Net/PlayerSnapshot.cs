using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>Cómo está un personaje en un tick del servidor, tal como viaja a los clientes.</summary>
    public struct PlayerSnapshot
    {
        public byte Id;
        public Vec3 Position;
        public Vec3 Velocity;
        public float FacingYaw;
        public Stance Stance;
        public Gait Gait;
        public bool Grounded;
        public bool Aiming;
        public float AirTime;

        /// <summary>Cuenta de saltos (da la vuelta en 255): si cambió, el personaje saltó.</summary>
        public byte Jumps;

        /// <summary>Número del último control de este jugador que el servidor ya procesó.</summary>
        public uint LastInput;

        public static PlayerSnapshot From(byte id, CharacterState state, byte jumps, uint lastInput) => new PlayerSnapshot
        {
            Id = id,
            Position = state.Position,
            Velocity = state.Velocity,
            FacingYaw = state.FacingYaw,
            Stance = state.Stance,
            Gait = state.Gait,
            Grounded = state.Grounded,
            Aiming = state.Aiming,
            AirTime = state.AirTime,
            Jumps = jumps,
            LastInput = lastInput,
        };

        /// <summary>Copia este estado en <paramref name="state"/> (sin tocar los eventos del tick).</summary>
        public void ApplyTo(CharacterState state)
        {
            state.Position = Position;
            state.Velocity = Velocity;
            state.FacingYaw = FacingYaw;
            state.Stance = Stance;
            state.Gait = Gait;
            state.Grounded = Grounded;
            state.Aiming = Aiming;
            state.AirTime = AirTime;
        }
    }
}
