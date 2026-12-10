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

        /// <summary>
        /// F3 parte C: el arresto entre jugadores (rendirse, esposar, reducir, cortar, la entrega); null si el servidor no
        /// lo lleva. Al ponerlo, lo que se secuestra es la mochila (y, si estaba robando, el golpe termina en arresto).
        /// </summary>
        public ServerArrests Arrests
        {
            get => arrests;
            set
            {
                arrests = value;
                if (arrests != null) arrests.Seize = SeizeBag;
                Wire();
            }
        }

        private ServerArrests arrests;

        /// <summary>
        /// F3 parte E: la fama por delitos, los grupos de hasta 3 y el reloj de la visita (rastrillaje); null si el servidor
        /// no los lleva.
        /// </summary>
        public ServerCrews Crews
        {
            get => crews;
            set
            {
                crews = value;
                Wire();
            }
        }

        private ServerCrews crews;

        private void Wire()
        {
            if (crews != null)
            {
                crews.Sweep = SweepPlayer;
                if (Roles != null) crews.SafeZone = Roles.MaskBlocked; // el Parador
            }
            if (arrests == null) return;
            arrests.Caught = crews != null ? crews.Caught : null;
            arrests.CutDone = crews != null ? (Action<ServerPlayer>)(p => crews.Crime(p, crews.Fame.CutPoints, "le cortó el arresto a otro")) : null;
        }

        /// <summary>
        /// F3 parte E: se le terminó la visita. El ladrón cae (parte "rastrillaje"); el policía termina el turno (lo ganado le
        /// queda para cobrar); el vecino sale con todo. Después la ventana lo lleva al Parador.
        /// </summary>
        private void SweepPlayer(ServerPlayer p)
        {
            if (p.Role != null && p.Role.IsRobber && arrests != null)
            {
                arrests.Sweep(p);
                return;
            }
            if (p.Role != null && p.Role.IsPolice && Police != null)
            {
                Police.Abandon(p);
                Police.Radio.Note(Now, $"Rastrillaje: {p.Name} terminó el turno");
                Raise(p, p.Role.EndPolice());
            }
        }

        private int SeizeBag(ServerPlayer p)
        {
            if (p.Bag == null) return 0;
            if (Heist != null && Heist.Actor == p) return Litoral.Simulation.Heists.HeistSystem.RobberArrested(Heist.State, p.Bag, Heist.Tuning);
            return p.Bag.Clear();
        }

        /// <summary>F3 parte C: un jugador se está yendo de la partida (antes de sacarlo): si estaba esposado, cae preso ya.</summary>
        public void Leaving(byte id)
        {
            if (arrests != null && players.TryGetValue(id, out ServerPlayer p)) arrests.Leaving(p, players.Values);
        }

        /// <summary>F2 parte C: el golpe chico del local (null si el servidor no tiene local).</summary>
        public ServerHeist Heist { get; set; }

        /// <summary>Tamaño de la mochila con que entra cada jugador.</summary>
        public int BagWidth { get; set; } = 5;
        public int BagHeight { get; set; } = 3;

        /// <summary>Prueba (F3 parte C): efectivo con que entra cada jugador (0: nada).</summary>
        public int StartCash { get; set; }

        /// <summary>Prueba (F3 parte C): mochila comprada con que entra cada jugador (0: la de arranque).</summary>
        public int StartBagWidth { get; set; }
        public int StartBagHeight { get; set; }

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
            if (StartBagWidth > 0 && StartBagHeight > 0) player.Bag.Upgrade(StartBagWidth, StartBagHeight);
            if (StartCash > 0) player.Bag.AddCash(StartCash);
            players[id] = player;
            arrests?.Joined(player);
            crews?.Joined(player);
            return player;
        }

        public void Remove(byte id)
        {
            if (!players.TryGetValue(id, out ServerPlayer player)) return;
            Heist?.Remove(player);
            Police?.Abandon(player);
            players.Remove(id);
            crews?.Left(player, players.Values);
        }

        /// <summary>Un tick del servidor: recarga lo que cada jugador puede procesar (tope de controles por segundo).</summary>
        public void Tick()
        {
            TickNumber++;
            float refill = NetProtocol.MaxInputsPerSecond * tickDuration;
            foreach (ServerPlayer p in players.Values) p.Budget = Math.Min(MaxBudget, p.Budget + refill);
            Heist?.Tick(players.Values, tickDuration);
            if (Heist != null && crews != null) HeistCrimes();
            arrests?.Tick(players.Values, tickDuration, Now, MaxViewAge);
            crews?.Tick(players.Values, tickDuration);
            if (Police == null) return;
            if (Heist != null)
            {
                foreach (Litoral.Simulation.Heists.HeistEvent e in Heist.State.Events)
                {
                    if (e == Litoral.Simulation.Heists.HeistEvent.PoliceDispatched) Police.Alarm(Heist.Place, Heist.PlaceName, Now);
                }
            }
            Police.Tick(Now, tickDuration, players.Values);
        }

        /// <summary>F3 parte E: los delitos del golpe que suman fama (abrir un mueble o la caja fuerte, escaparse con algo).</summary>
        private void HeistCrimes()
        {
            ServerPlayer actor = Heist.Actor;
            if (actor == null) return;
            foreach (Litoral.Simulation.Heists.HeistEvent e in Heist.State.Events)
            {
                if (e == Litoral.Simulation.Heists.HeistEvent.LootTaken)
                {
                    int fixture = Heist.State.LastLootFixture;
                    bool safe = fixture >= 0 && fixture < Heist.Layout.Fixtures.Count
                        && Heist.Layout.Fixtures[fixture].Kind == Litoral.Simulation.Heists.HeistSpotKind.Safe;
                    crews.Crime(actor, safe ? crews.Fame.SafePoints : crews.Fame.ContainerPoints, safe ? "abrió la caja fuerte" : "abrió un mueble");
                }
                if (e == Litoral.Simulation.Heists.HeistEvent.Escaped && actor.Bag != null && actor.Bag.TotalValue > 0)
                    crews.Crime(actor, crews.Fame.EscapeBonus, "se escapó del golpe con botín");
            }
        }

        /// <summary>F3 parte E: un pedido del grupo (invitar, contestar, dejarlo).</summary>
        public Litoral.Simulation.Groups.CrewRefusal CrewRequest(byte id, CrewRequestKind kind, byte target)
        {
            if (crews == null || !players.TryGetValue(id, out ServerPlayer p)) return Litoral.Simulation.Groups.CrewRefusal.NoOne;
            return crews.Request(p, kind, target, players.Values);
        }

        /// <summary>F3 parte D: un pedido del arresto (saldo, coima, respuesta).</summary>
        public Litoral.Simulation.Police.BribeRefusal ArrestRequest(byte id, ArrestRequestKind kind, int amount)
        {
            if (arrests == null || !players.TryGetValue(id, out ServerPlayer p)) return Litoral.Simulation.Police.BribeRefusal.NotDetained;
            return arrests.Request(p, kind, amount, players.Values);
        }

        /// <summary>F3 parte B: un pedido en la mesa de entradas de la comisaría.</summary>
        public Litoral.Simulation.Police.PoliceRefusal PoliceRequest(byte id, PoliceRequestKind kind)
        {
            if (Police == null || !players.TryGetValue(id, out ServerPlayer p)) return Litoral.Simulation.Police.PoliceRefusal.TooFar;
            bool wasPolice = p.Duty.OnDuty;
            Litoral.Simulation.Police.PoliceRefusal refusal = Police.Request(p, kind, players.Values);
            if (refusal == Litoral.Simulation.Police.PoliceRefusal.None && kind == PoliceRequestKind.Barrier)
                Police.Radio.Note(Now, $"{p.Name} bajó la barrera en {Police.Barrier.Name}");
            if (refusal == Litoral.Simulation.Police.PoliceRefusal.None && wasPolice != p.Duty.OnDuty)
            {
                Police.Radio.Note(Now, !p.Duty.OnDuty ? $"{p.Name} terminó el turno"
                    : kind == PoliceRequestKind.Reinforce ? $"{p.Name} respondió el llamado de refuerzo" : $"{p.Name} entró de turno");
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
            p.SurrenderHeld = command.SurrenderHeld;
            p.ArrestHeld = command.ArrestHeld;
            if (command.OrderPressed) p.OrderPressed = true;
            p.LastView = command.HasView ? ViewSeconds(ExpandViewTime(command.ViewTime, TickNumber), tickDuration) : -1;
            if (command.Teleport && command.TeleportFirst) Travel(p, command);
            FillCrowd(p, command);
            // F3 parte C: con las manos arriba, esposado o viendo el parte no se mueve (la ventana hace lo mismo).
            bool frozen = arrests != null && arrests.Ensure(p).Immobile;
            CharacterMovementSystem.Tick(p.State, frozen ? PlayerCommand.Frozen(command.Input) : command.Input, tuning, p.Crowd, tickDuration);
            if (p.State.JustJumped) p.Jumps++;
            if (p.State.Position.Y < RespawnBelowY) Place(p, p.Spawn, p.SpawnYaw);
            if (command.Teleport && !command.TeleportFirst) Travel(p, command);
            arrests?.StepPlayer(p, tickDuration);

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
            // F3 parte D: la barrera baja frena a los ladrones (vecinos y policías pasan).
            if (Police?.Barrier != null && p.Role != null && p.Role.IsRobber && !p.Role.IsPolice) Police.Barrier.AddTo(p.Crowd);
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
            // F3 parte C: rendido o esposado no se viaja (viendo el parte sí: es la vuelta al lugar elegido).
            bool held = p.Custody != null && p.Custody.Immobile && !p.Custody.InReport;
            if (held || TeleportAllowed == null || !TeleportAllowed(command.TeleportPosition))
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
            crews?.LeftCity(p);
            arrests?.Respawned(p); // después del parte, la ventana lo lleva al Parador: ahí vuelve a moverse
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
            if (e == RoleEvent.None) return;
            crews?.RoleChanged(p, e, players.Values);
            RoleChanged?.Invoke(p, e);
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
