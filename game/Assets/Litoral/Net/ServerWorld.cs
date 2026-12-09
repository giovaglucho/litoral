using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;

namespace Litoral.Net
{
    /// <summary>
    /// Lo que decide el servidor: mueve a cada jugador con sus controles, en orden y una sola vez cada uno, con el mismo
    /// <see cref="CharacterMovementSystem"/> que usa el cliente para predecir (si nada se pierde, llegan exactamente al mismo
    /// lugar). Además (F2) acepta o no los viajes, lo hace reaparecer si se cae del mapa y le lleva el rol.
    /// </summary>
    public sealed class ServerWorld
    {
        private const float MaxBudget = 10f;

        /// <summary>Lo más atrás que se acepta "donde los veía" (más es trampa o un corte largo).</summary>
        public const float MaxViewAge = 0.75f;

        private readonly Dictionary<byte, ServerPlayer> players = new Dictionary<byte, ServerPlayer>();
        private readonly MovementTuning tuning;
        private readonly float tickDuration;

        public ServerWorld(MovementTuning tuning, float tickDuration, RoleRules roles = null)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.tickDuration = tickDuration;
            Roles = roles;
        }

        public IReadOnlyCollection<ServerPlayer> Players => players.Values;

        public RoleRules Roles { get; }

        /// <summary>Lugares a los que el juego puede llevar a un jugador (los viajes del Parador). Null: ninguno.</summary>
        public Func<Vec3, bool> TeleportAllowed { get; set; }

        /// <summary>Por debajo de esta altura, vuelve a su lugar (igual que en el cliente).</summary>
        public float RespawnBelowY { get; set; } = -20f;

        /// <summary>Cambió el rol de un jugador (para avisar).</summary>
        public event Action<ServerPlayer, RoleEvent> RoleChanged;

        /// <summary>F3 parte B: la comisaría (mesa de entradas y radio de la policía); null si el servidor no la tiene.</summary>
        public ServerPolice Police { get; set; }

        /// <summary>Segundos del servidor ahora.</summary>
        public double Now => TickNumber * (double)tickDuration;

        /// <summary>F2 parte C: el golpe chico del local (null si el servidor no tiene local).</summary>
        public ServerHeist Heist { get; set; }

        /// <summary>Tamaño de la mochila con que entra cada jugador.</summary>
        public int BagWidth { get; set; } = 5;
        public int BagHeight { get; set; } = 3;

        /// <summary>F3 parte A: radio del cuerpo de cada jugador para chocar entre ellos (0: se atraviesan).</summary>
        public float BodyRadius { get; set; }

        /// <summary>Número del tick (el mismo de las fotos que reciben los clientes).</summary>
        public uint TickNumber { get; private set; }

        public ServerPlayer Get(byte id) => players.TryGetValue(id, out ServerPlayer p) ? p : null;

        public ServerPlayer Add(byte id, Vec3 spawn, float yaw, ICharacterCollision collision, string name = null)
        {
            var player = new ServerPlayer
            {
                Id = id,
                Name = name ?? $"Jugador {id}",
                State = new CharacterState { Position = spawn, FacingYaw = yaw },
                Collision = collision ?? throw new ArgumentNullException(nameof(collision)),
                Crowd = new CrowdCollision(collision, BodyRadius) { SelfId = id },
                Spawn = spawn,
                SpawnYaw = yaw,
                Budget = MaxBudget,
            };
            if (Roles != null)
            {
                bool inCity = Roles.InCity(spawn);
                player.Role = new PlayerRole(Roles.Tuning, inCity);
                player.Watcher = new PassWatcher(Roles.Passes, spawn, inCity);
            }
            player.Bag = new Backpack(BagWidth, BagHeight);
            players[id] = player;
            return player;
        }

        public void Remove(byte id)
        {
            if (!players.TryGetValue(id, out ServerPlayer player)) return;
            Heist?.Remove(player);
            Police?.Abandon(player);
            players.Remove(id);
        }

        /// <summary>Un tick del servidor: recarga lo que cada jugador puede procesar (tope de controles por segundo).</summary>
        public void Tick()
        {
            TickNumber++;
            float refill = NetProtocol.MaxInputsPerSecond * tickDuration;
            foreach (ServerPlayer p in players.Values) p.Budget = Math.Min(MaxBudget, p.Budget + refill);
            Heist?.Tick(players.Values, tickDuration);
            if (Police == null) return;
            if (Heist != null)
            {
                foreach (Litoral.Simulation.Heists.HeistEvent e in Heist.State.Events)
                {
                    if (e == Litoral.Simulation.Heists.HeistEvent.PoliceDispatched) Police.Alarm(Heist.Place, Heist.PlaceName, Now);
                }
            }
            Police.Tick(Now);
        }

        /// <summary>F3 parte B: un pedido en la mesa de entradas de la comisaría.</summary>
        public Litoral.Simulation.Police.PoliceRefusal PoliceRequest(byte id, PoliceRequestKind kind)
        {
            if (Police == null || !players.TryGetValue(id, out ServerPlayer p)) return Litoral.Simulation.Police.PoliceRefusal.TooFar;
            bool wasPolice = p.Duty.OnDuty;
            Litoral.Simulation.Police.PoliceRefusal refusal = Police.Request(p, kind, players.Values);
            if (refusal == Litoral.Simulation.Police.PoliceRefusal.None && wasPolice != p.Duty.OnDuty)
            {
                Police.Radio.Note(Now, p.Duty.OnDuty ? $"{p.Name} entró de turno" : $"{p.Name} terminó el turno");
                Raise(p, p.Duty.OnDuty ? RoleEvent.BecamePolice : RoleEvent.PoliceShiftEnded);
            }
            return refusal;
        }

        /// <summary>Policías de turno ahora.</summary>
        public int PoliceOnDuty => ServerPolice.OnDuty(players.Values);

        /// <summary>
        /// Llegaron controles de un jugador: <paramref name="newestFirst"/>[k] es el número <paramref name="newest"/> − k.
        /// Procesa los que todavía no se procesaron, del más viejo al más nuevo. Devuelve cuántos procesó.
        /// </summary>
        public int ReceiveInputs(byte id, uint newest, IReadOnlyList<PlayerCommand> newestFirst)
        {
            if (!players.TryGetValue(id, out ServerPlayer p) || newestFirst.Count == 0 || newest <= p.LastInput) return 0;
            uint oldestCarried = newest - (uint)Math.Min(newestFirst.Count - 1, (int)newest - 1);
            uint first = Math.Max(p.LastInput + 1, oldestCarried);
            if (first > p.LastInput + 1) p.LostInputs += (int)(first - p.LastInput - 1);
            int processed = 0;
            for (uint seq = first; seq <= newest; seq++)
            {
                if (p.Budget < 1f) break;
                Step(p, newestFirst[(int)(newest - seq)]);
                p.Budget -= 1f;
                p.LastInput = seq;
                processed++;
            }
            return processed;
        }

        /// <summary>Lo mismo que hace el cliente en un tick, en el mismo orden: moverse, caerse del mapa, viajar; y el rol.</summary>
        private void Step(ServerPlayer p, in PlayerCommand command)
        {
            p.HeldOption = command.HeldOption;
            if (command.Teleport && command.TeleportFirst) Travel(p, command);
            FillCrowd(p, command);
            CharacterMovementSystem.Tick(p.State, command.Input, tuning, p.Crowd, tickDuration);
            if (p.State.JustJumped) p.Jumps++;
            if (p.State.Position.Y < RespawnBelowY) Place(p, p.Spawn, p.SpawnYaw);
            if (command.Teleport && !command.TeleportFirst) Travel(p, command);

            if (p.Role == null) return;
            switch (p.Watcher.Update(p.State.Position))
            {
                case PassCrossingKind.EnteredCity:
                    Raise(p, p.Role.EnterCity());
                    break;
                case PassCrossingKind.LeftCity:
                    LeaveCity(p);
                    break;
            }
            bool holding = command.MaskHeld && (p.Role.MaskOn || !Roles.MaskBlocked(p.State.Position));
            Raise(p, p.Role.Tick(holding, p.State.Velocity.HorizontalLength, tickDuration));
        }

        /// <summary>Los demás jugadores, donde están ahora, para chocar con ellos (F3 parte A).</summary>
        /// <remarks>
        /// Si el comando dice en qué momento los veía su ventana, se los pone ahí (con las mismas fotos y la misma cuenta
        /// que hizo la ventana): el que se mueve choca con lo que vio, y su predicción da igual que acá.
        /// </remarks>
        private void FillCrowd(ServerPlayer p, in PlayerCommand command)
        {
            p.Crowd.ClearOthers();
            if (BodyRadius <= 0f) return;
            double now = TickNumber * (double)tickDuration;
            double view = command.HasView ? ViewSeconds(ExpandViewTime(command.ViewTime, TickNumber), tickDuration) : now;
            bool past = command.HasView && view <= now && now - view <= MaxViewAge;
            foreach (ServerPlayer other in players.Values)
            {
                if (other == p) continue;
                if (past && other.History.Sample(view, out PlayerSnapshot seen))
                {
                    p.Crowd.AddOther(seen.Position, seen.BodyHeight(tuning), other.Id);
                    continue;
                }
                p.Crowd.AddOther(other.State.Position, CharacterMovementSystem.HeightOf(other.State, tuning), other.Id);
            }
        }

        /// <summary>Segundos del servidor de un momento en dieciseisavos de tick (la misma cuenta en la ventana y acá).</summary>
        public static double ViewSeconds(uint viewTime, float tickDuration) => viewTime / 16.0 * tickDuration;

        /// <summary>Dieciseisavos de tick de un momento en segundos del servidor (redondeado).</summary>
        public static uint ViewTimeOf(double seconds, float tickDuration) =>
            seconds <= 0 ? 0u : (uint)Math.Round(seconds / tickDuration * 16.0);

        /// <summary>Completa los 16 bits que viajan con el valor más cercano al tick actual.</summary>
        public static uint ExpandViewTime(uint low16, uint tickNumber)
        {
            long reference = (long)tickNumber * 16;
            long candidate = (reference & ~0xFFFFL) | (low16 & 0xFFFF);
            if (candidate - reference > 0x8000) candidate -= 0x10000;
            else if (reference - candidate > 0x8000) candidate += 0x10000;
            return candidate < 0 ? 0u : (uint)candidate;
        }

        /// <summary>Un viaje: si el lugar está permitido, lo lleva ahí (y ahí reaparece si se cae); si no, lo cuenta.</summary>
        private void Travel(ServerPlayer p, in PlayerCommand command)
        {
            if (TeleportAllowed == null || !TeleportAllowed(command.TeleportPosition))
            {
                p.RefusedTeleports++;
                return;
            }
            Place(p, command.TeleportPosition, command.TeleportYaw);
            p.Spawn = command.TeleportPosition;
            p.SpawnYaw = command.TeleportYaw;
            if (p.Watcher == null) return;
            bool inCity = Roles.InCity(command.TeleportPosition);
            p.Watcher.Teleport(command.TeleportPosition, inCity);
            if (inCity) Raise(p, p.Role.EnterCity());
            else LeaveCity(p);
        }

        /// <summary>Salió de la Ciudad: se terminan los roles; si estaba de turno, el turno también (cobra después).</summary>
        private void LeaveCity(ServerPlayer p)
        {
            bool onDuty = p.Duty.OnDuty;
            Raise(p, p.Role.LeaveCity());
            if (!onDuty || Police == null) return;
            Police.Abandon(p);
            Police.Radio.Note(Now, $"{p.Name} dejó la Ciudad y el turno");
            Raise(p, RoleEvent.PoliceShiftEnded);
        }

        private static void Place(ServerPlayer p, Vec3 position, float yaw)
        {
            p.State = new CharacterState { Position = position, FacingYaw = yaw };
        }

        private void Raise(ServerPlayer p, RoleEvent e)
        {
            if (e != RoleEvent.None) RoleChanged?.Invoke(p, e);
        }

        /// <summary>Foto de todos los personajes.</summary>
        public void Snapshot(List<PlayerSnapshot> into)
        {
            into.Clear();
            double time = TickNumber * (double)tickDuration;
            foreach (ServerPlayer p in players.Values)
            {
                PlayerSnapshot snapshot = PlayerSnapshot.From(p);
                p.History.Add(time, snapshot);
                into.Add(snapshot);
            }
        }
    }
}
