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

        /// <summary>Pasamontañas puesto (F2).</summary>
        public bool MaskOn;

        /// <summary>Es ladrón (F2).</summary>
        public bool Robber;

        /// <summary>Está en la Ciudad (fuera de ella no hay roles).</summary>
        public bool InCity;

        /// <summary>Está de turno en la policía (F3 parte B): se ve de uniforme.</summary>
        public bool Police;

        /// <summary>F3 parte C: manos arriba (rendido), esposado esperando la entrega, o viendo el parte (preso).</summary>
        public bool Surrendered;
        public bool Detained;
        public bool Arrested;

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

        /// <summary>Altura del cuerpo según la postura (para chocar, F3 parte A).</summary>
        public float BodyHeight(MovementTuning tuning) => Stance == Stance.Crouching ? tuning.CrouchingHeight : tuning.StandingHeight;

        public static PlayerSnapshot From(ServerPlayer player)
        {
            PlayerSnapshot snapshot = From(player.Id, player.State, player.Jumps, player.LastInput);
            if (player.Role != null)
            {
                snapshot.MaskOn = player.Role.MaskOn;
                snapshot.Robber = player.Role.IsRobber;
                snapshot.InCity = player.Role.InCity;
                snapshot.Police = player.Role.IsPolice;
            }
            if (player.Custody != null)
            {
                var status = player.Custody.Status;
                snapshot.Surrendered = status == Litoral.Simulation.Custody.CustodyStatus.Surrendered;
                snapshot.Detained = status == Litoral.Simulation.Custody.CustodyStatus.Detained;
                snapshot.Arrested = player.Custody.InReport;
            }
            return snapshot;
        }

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
