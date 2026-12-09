using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Lo que decide el servidor (F1): mueve a cada jugador con sus controles, en orden y una sola vez cada uno, con el mismo
    /// <see cref="CharacterMovementSystem"/> que usa el cliente para predecir. Así, si nada se pierde, el cliente y el
    /// servidor llegan exactamente al mismo lugar.
    /// </summary>
    public sealed class ServerWorld
    {
        private const float MaxBudget = 10f;

        private readonly Dictionary<byte, ServerPlayer> players = new Dictionary<byte, ServerPlayer>();
        private readonly MovementTuning tuning;
        private readonly float tickDuration;

        public ServerWorld(MovementTuning tuning, float tickDuration)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.tickDuration = tickDuration;
        }

        public IReadOnlyCollection<ServerPlayer> Players => players.Values;

        public ServerPlayer Get(byte id) => players.TryGetValue(id, out ServerPlayer p) ? p : null;

        public ServerPlayer Add(byte id, Vec3 spawn, float yaw, ICharacterCollision collision)
        {
            var player = new ServerPlayer
            {
                Id = id,
                State = new CharacterState { Position = spawn, FacingYaw = yaw },
                Collision = collision ?? throw new ArgumentNullException(nameof(collision)),
                Budget = MaxBudget,
            };
            players[id] = player;
            return player;
        }

        public void Remove(byte id) => players.Remove(id);

        /// <summary>Un tick del servidor: recarga lo que cada jugador puede procesar (tope de controles por segundo).</summary>
        public void Tick()
        {
            float refill = NetProtocol.MaxInputsPerSecond * tickDuration;
            foreach (ServerPlayer p in players.Values) p.Budget = Math.Min(MaxBudget, p.Budget + refill);
        }

        /// <summary>
        /// Llegaron controles de un jugador: <paramref name="newestFirst"/>[k] es el control número <paramref name="newest"/> − k.
        /// Procesa los que todavía no se procesaron, del más viejo al más nuevo. Devuelve cuántos procesó.
        /// </summary>
        public int ReceiveInputs(byte id, uint newest, IReadOnlyList<CharacterInput> newestFirst)
        {
            if (!players.TryGetValue(id, out ServerPlayer p) || newestFirst.Count == 0 || newest <= p.LastInput) return 0;
            uint oldestCarried = newest - (uint)Math.Min(newestFirst.Count - 1, (int)newest - 1);
            uint first = Math.Max(p.LastInput + 1, oldestCarried);
            if (first > p.LastInput + 1) p.LostInputs += (int)(first - p.LastInput - 1);
            int processed = 0;
            for (uint seq = first; seq <= newest; seq++)
            {
                if (p.Budget < 1f) break;
                CharacterInput input = newestFirst[(int)(newest - seq)];
                CharacterMovementSystem.Tick(p.State, input, tuning, p.Collision, tickDuration);
                if (p.State.JustJumped) p.Jumps++;
                p.Budget -= 1f;
                p.LastInput = seq;
                processed++;
            }
            return processed;
        }

        /// <summary>Foto de todos los personajes.</summary>
        public void Snapshot(List<PlayerSnapshot> into)
        {
            into.Clear();
            foreach (ServerPlayer p in players.Values) into.Add(PlayerSnapshot.From(p.Id, p.State, p.Jumps, p.LastInput));
        }
    }
}
