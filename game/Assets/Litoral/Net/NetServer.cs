using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using LiteNetLib;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;

namespace Litoral.Net
{
    /// <summary>
    /// El servidor de F1 sobre LiteNetLib: acepta jugadores, les da número y lugar, procesa sus controles en
    /// <see cref="ServerWorld"/> y en cada tick les manda a todos la foto de todos.
    /// Los cuerpos para los choques los pone quien lo usa (<see cref="CreateBody"/>), porque viven en el motor.
    /// </summary>
    public sealed class NetServer : INetEventListener, IDisposable
    {
        public const int MaxPlayers = 16;

        private readonly ServerWorld world;
        private readonly Dictionary<int, byte> idsByPeer = new Dictionary<int, byte>();
        private readonly List<NetPeer> peers = new List<NetPeer>();
        private readonly List<PlayerSnapshot> snapshot = new List<PlayerSnapshot>();
        private readonly List<PlayerCommand> inputs = new List<PlayerCommand>();
        private readonly NetDataWriter writer = new NetDataWriter();
        private readonly NetDataWriter heistWriter = new NetDataWriter();
        private readonly Dictionary<int, byte[]> lastHeist = new Dictionary<int, byte[]>();
        private readonly NetDataWriter policeWriter = new NetDataWriter();
        private readonly Dictionary<int, byte[]> lastPolice = new Dictionary<int, byte[]>();
        private readonly NetDataWriter arrestWriter = new NetDataWriter();
        private readonly Dictionary<int, byte[]> lastArrest = new Dictionary<int, byte[]>();
        private readonly NetDataWriter crewWriter = new NetDataWriter();
        private readonly Dictionary<int, byte[]> lastCrew = new Dictionary<int, byte[]>();
        private NetManager manager;

        public NetServer(MovementTuning tuning, float tickDuration, RoleRules roles = null)
        {
            world = new ServerWorld(tuning, tickDuration, roles);
            world.RoleChanged += OnRoleChanged;
        }

        /// <summary>Se fue un jugador; <c>fell</c>: era ladrón, así que cae (F2: "desconectarse siendo ladrón = caer").</summary>
        public event Action<ServerPlayer, bool> PlayerLeft;

        /// <summary>Lugar para el jugador nuevo (número 1, 2, …).</summary>
        public Func<byte, SpawnPoint> SpawnFor { get; set; }

        /// <summary>Crea el cuerpo de un jugador nuevo para los choques.</summary>
        public Func<byte, SpawnPoint, ICharacterCollision> CreateBody { get; set; }

        /// <summary>Se fue un jugador: sacar su cuerpo.</summary>
        public Action<byte> RemoveBody { get; set; }

        public event Action<string> Log;

        public ServerWorld World => world;
        public int PlayerCount => peers.Count;
        public uint Tick { get; private set; }

        /// <summary>Pedidos de objetos que el servidor no aceptó (de quien no roba, de objetos que no están, etc.).</summary>
        public int RefusedRequests { get; private set; }
        public long BytesSent => manager?.Statistics.BytesSent ?? 0;
        public long BytesReceived => manager?.Statistics.BytesReceived ?? 0;

        /// <summary>
        /// Abre el puerto. Con <paramref name="localOnly"/> solo atiende a la misma PC (sin pedir permiso al firewall);
        /// para jugar entre PCs hay que abrirlo a la red.
        /// </summary>
        public bool Start(int port, bool localOnly)
        {
            manager = new NetManager(this) { EnableStatistics = true, AutoRecycle = true, DisconnectTimeout = 5000 };
            bool ok = localOnly ? manager.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, port) : manager.Start(port);
            Log?.Invoke(ok ? $"Servidor escuchando en el puerto {port}{(localOnly ? " (solo esta PC)" : "")}" : $"No se pudo abrir el puerto {port}");
            return ok;
        }

        public void Poll() => manager?.PollEvents();

        /// <summary>Un tick: recarga los topes y manda la foto a todos.</summary>
        public void Step()
        {
            Tick++;
            world.Tick();
            if (peers.Count == 0) return;
            world.Snapshot(snapshot);
            writer.Reset();
            SnapshotCodec.Write(writer, Tick, snapshot);
            foreach (NetPeer peer in peers) peer.Send(writer, DeliveryMethod.Sequenced);
            SendHeist();
            SendPolice();
            SendArrest();
            SendCrew();
        }

        /// <summary>F3 parte E: a cada jugador, su fama, su grupo y su visita; solo si cambió (la visita, una vez por segundo).</summary>
        private void SendCrew()
        {
            if (world.Crews == null) return;
            foreach (NetPeer peer in peers)
            {
                ServerPlayer player = world.Get(IdOf(peer));
                if (player == null) continue;
                crewWriter.Reset();
                CrewCodec.Write(crewWriter, player, world.Crews);
                if (lastCrew.TryGetValue(peer.Id, out byte[] last) && SamePrefix(last, crewWriter.Data, crewWriter.Length)) continue;
                lastCrew[peer.Id] = crewWriter.CopyData();
                peer.Send(crewWriter, DeliveryMethod.ReliableOrdered);
            }
        }

        /// <summary>F3 parte C: a cada jugador, lo suyo del arresto; solo si cambió.</summary>
        private void SendArrest()
        {
            if (world.Arrests == null) return;
            foreach (NetPeer peer in peers)
            {
                ServerPlayer player = world.Get(IdOf(peer));
                if (player == null) continue;
                arrestWriter.Reset();
                ArrestCodec.Write(arrestWriter, player, world.Players, world.Arrests.Tuning.BribeOffers);
                if (lastArrest.TryGetValue(peer.Id, out byte[] last) && SamePrefix(last, arrestWriter.Data, arrestWriter.Length)) continue;
                lastArrest[peer.Id] = arrestWriter.CopyData();
                peer.Send(arrestWriter, DeliveryMethod.ReliableOrdered);
            }
        }

        /// <summary>F3 parte B: a cada jugador, lo suyo de la policía (cupo, turno, respuesta y, de turno, la radio); solo si cambió.</summary>
        private void SendPolice()
        {
            ServerPolice police = world.Police;
            if (police == null) return;
            int onDuty = world.PoliceOnDuty;
            bool callOpen = police.CallOpen(world.Players);
            foreach (NetPeer peer in peers)
            {
                ServerPlayer player = world.Get(IdOf(peer));
                if (player == null) continue;
                policeWriter.Reset();
                PoliceCodec.Write(policeWriter, player, police, onDuty, callOpen);
                if (lastPolice.TryGetValue(peer.Id, out byte[] last) && SamePrefix(last, policeWriter.Data, policeWriter.Length)) continue;
                lastPolice[peer.Id] = policeWriter.CopyData();
                peer.Send(policeWriter, DeliveryMethod.ReliableOrdered);
            }
        }

        /// <summary>
        /// F2 parte C: a cada jugador, el golpe como lo tiene que ver él (lo compartido, su mochila y, si es el que roba,
        /// lo privado). Solo cuando cambió algo o hubo avisos; por el canal confiable y en orden.
        /// </summary>
        private void SendHeist()
        {
            ServerHeist heist = world.Heist;
            if (heist == null) return;
            foreach (NetPeer peer in peers)
            {
                ServerPlayer player = world.Get(IdOf(peer));
                if (player == null) continue;
                bool mine = heist.Actor == player;
                heistWriter.Reset();
                heistWriter.Put((byte)MessageType.Heist);
                heistWriter.Put(heist.Generation);
                heistWriter.Put(mine);
                heistWriter.Put(player.HeistRequestsSeen);
                HeistCodec.WriteShared(heistWriter, heist.State);
                HeistCodec.WriteGrid(heistWriter, player.Bag.Grid);
                if (mine) HeistCodec.WritePrivate(heistWriter, heist.State);
                int stateLength = heistWriter.Length;
                HeistCodec.WriteEvents(heistWriter, heist.State.Events);
                bool changed = !lastHeist.TryGetValue(peer.Id, out byte[] last) || !SamePrefix(last, heistWriter.Data, stateLength);
                if (!changed && heist.State.Events.Count == 0) continue;
                if (changed)
                {
                    var copy = new byte[stateLength];
                    Array.Copy(heistWriter.Data, copy, stateLength);
                    lastHeist[peer.Id] = copy;
                }
                peer.Send(heistWriter, DeliveryMethod.ReliableOrdered);
            }
        }

        private static bool SamePrefix(byte[] last, byte[] data, int length)
        {
            if (last.Length != length) return false;
            for (int i = 0; i < length; i++) if (last[i] != data[i]) return false;
            return true;
        }

        /// <summary>Número del jugador que usa esa conexión (0 si no hay).</summary>
        public byte IdOf(NetPeer peer) => idsByPeer.TryGetValue(peer.Id, out byte id) ? id : (byte)0;

        public IReadOnlyList<NetPeer> Peers => peers;

        public void Dispose()
        {
            manager?.Stop();
            manager = null;
        }

        void INetEventListener.OnConnectionRequest(ConnectionRequest request)
        {
            if (peers.Count >= MaxPlayers)
            {
                request.Reject();
                return;
            }
            // Lo que manda el cliente al conectarse: la clave y el nombre.
            if (!request.Data.TryGetString(out string key) || key != NetProtocol.ConnectionKey)
            {
                request.Reject();
                return;
            }
            request.Data.TryGetString(out string name);
            NetPeer peer = request.Accept();
            if (peer != null) peer.Tag = PlayerNames.Clean(name);
        }

        void INetEventListener.OnPeerConnected(NetPeer peer)
        {
            byte id = FreeId();
            SpawnPoint spawn = SpawnFor?.Invoke(id) ?? default;
            ICharacterCollision body = CreateBody?.Invoke(id, spawn);
            var taken = new List<string>();
            foreach (ServerPlayer other in world.Players) taken.Add(other.Name);
            string name = PlayerNames.Unique(peer.Tag as string ?? $"Jugador {id}", taken);
            world.Add(id, spawn.Position, spawn.Yaw, body, name);
            idsByPeer[peer.Id] = id;
            peers.Add(peer);
            writer.Reset();
            writer.Put((byte)MessageType.Welcome);
            writer.Put(id);
            writer.Put(spawn.Position.X);
            writer.Put(spawn.Position.Y);
            writer.Put(spawn.Position.Z);
            writer.Put(spawn.Yaw);
            writer.Put(Tick);
            peer.Send(writer, DeliveryMethod.ReliableOrdered);
            Log?.Invoke($"Entró {name} (jugador {id}, {peer}); ahora son {peers.Count}");
            SendRoster();
            Notice($"{name} entró a la partida.");
        }

        void INetEventListener.OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
        {
            if (!idsByPeer.TryGetValue(peer.Id, out byte id)) return;
            ServerPlayer player = world.Get(id);
            world.Leaving(id); // F3 parte C: si estaba esposado, la entrega es ya
            bool fell = player?.Role != null && player.Role.DisconnectCountsAsFall && (player.Custody == null || !player.Custody.InReport);
            // F2 parte C: el que cae pierde lo que lleva en la mochila (vive en el servidor).
            int lost = fell && player.Bag != null ? player.Bag.TotalValue : 0;
            if (fell && player.Bag != null) player.Bag.Clear();
            lastHeist.Remove(peer.Id);
            lastPolice.Remove(peer.Id);
            lastArrest.Remove(peer.Id);
            lastCrew.Remove(peer.Id);
            idsByPeer.Remove(peer.Id);
            peers.Remove(peer);
            world.Remove(id);
            RemoveBody?.Invoke(id);
            string name = player?.Name ?? $"Jugador {id}";
            Log?.Invoke($"Se fue {name} (jugador {id}, {info.Reason}){(fell ? $" siendo ladrón: cae y pierde la mochila (valía {lost})" : "")}; quedan {peers.Count}");
            if (player != null) PlayerLeft?.Invoke(player, fell);
            SendRoster();
            Notice(fell ? $"{name} se desconectó siendo ladrón: cae." : $"{name} salió de la partida.");
        }

        /// <summary>Un aviso para todos los jugadores (confiable).</summary>
        public void Notice(string text)
        {
            if (peers.Count == 0) return;
            writer.Reset();
            writer.Put((byte)MessageType.Notice);
            writer.Put(text, 200);
            foreach (NetPeer p in peers) p.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        private void SendRoster()
        {
            if (peers.Count == 0) return;
            writer.Reset();
            writer.Put((byte)MessageType.Roster);
            writer.Put((byte)world.Players.Count);
            foreach (ServerPlayer p in world.Players)
            {
                writer.Put(p.Id);
                writer.Put(p.Name, PlayerNames.MaxLength * 2);
            }
            foreach (NetPeer p in peers) p.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        private void OnRoleChanged(ServerPlayer player, Litoral.Simulation.Roles.RoleEvent e)
        {
            if (e == Litoral.Simulation.Roles.RoleEvent.BecameRobber) Log?.Invoke($"{player.Name} es ladrón");
            if (e == Litoral.Simulation.Roles.RoleEvent.BecamePolice)
            {
                string text = $"{player.Name} entró de turno en la policía ({world.PoliceOnDuty} de {world.Police?.Tuning.Slots}).";
                Log?.Invoke(text);
                Notice(text);
            }
            if (e == Litoral.Simulation.Roles.RoleEvent.PoliceShiftEnded)
            {
                string text = $"{player.Name} terminó el turno de policía.";
                Log?.Invoke(text);
                Notice(text);
            }
        }

        void INetEventListener.OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod method)
        {
            if (!idsByPeer.TryGetValue(peer.Id, out byte id) || reader.AvailableBytes < 2) return;
            var type = (MessageType)reader.GetByte();
            if (type == MessageType.HeistRequest)
            {
                ServerPlayer requester = world.Get(id);
                if (requester != null) requester.HeistRequestsSeen++;
                if (HeistRequest.TryRead(reader, out HeistRequest request) && requester != null)
                {
                    bool ok = world.Heist != null && world.Heist.Request(requester, request);
                    if (!ok) RefusedRequests++;
                }
                return;
            }
            if (type == MessageType.PoliceRequest)
            {
                PoliceRequestKind kind = PoliceCodec.ReadRequest(reader);
                if (kind == PoliceRequestKind.None) return;
                Litoral.Simulation.Police.PoliceRefusal refusal = world.PoliceRequest(id, kind);
                Log?.Invoke($"Mesa de entradas: {world.Get(id)?.Name} pide {kind}: {refusal}");
                return;
            }
            if (type == MessageType.ArrestRequest)
            {
                ArrestRequestKind kind = ArrestCodec.ReadRequest(reader, out int amount);
                if (kind == ArrestRequestKind.None) return;
                Litoral.Simulation.Police.BribeRefusal refusal = world.ArrestRequest(id, kind, amount);
                if (kind != ArrestRequestKind.Balance) Log?.Invoke($"Arresto: {world.Get(id)?.Name} pide {kind} {amount}: {refusal}");
                return;
            }
            if (type == MessageType.CrewRequest)
            {
                CrewRequestKind kind = CrewCodec.ReadRequest(reader, out byte target);
                if (kind == CrewRequestKind.None) return;
                Litoral.Simulation.Groups.CrewRefusal refusal = world.CrewRequest(id, kind, target);
                if (refusal != Litoral.Simulation.Groups.CrewRefusal.None) Log?.Invoke($"Grupo: {world.Get(id)?.Name} pide {kind} {target}: {refusal}");
                return;
            }
            if (type != MessageType.Inputs || reader.AvailableBytes < 5) return;
            uint newest = reader.GetUInt();
            int count = reader.GetByte();
            if (count == 0 || count > NetProtocol.InputRedundancy) return;
            inputs.Clear();
            for (int i = 0; i < count; i++)
            {
                if (!InputCodec.TryRead(reader, out PlayerCommand command)) return; // paquete cortado: se descarta entero
                inputs.Add(command);
            }
            world.ReceiveInputs(id, newest, inputs);
        }

        void INetEventListener.OnNetworkError(IPEndPoint endPoint, SocketError socketError) =>
            Log?.Invoke($"Error de red con {endPoint}: {socketError}");

        void INetEventListener.OnNetworkReceiveUnconnected(IPEndPoint remoteEndPoint, NetPacketReader reader,
            UnconnectedMessageType messageType)
        {
        }

        void INetEventListener.OnNetworkLatencyUpdate(NetPeer peer, int latency)
        {
        }

        private byte FreeId()
        {
            for (byte id = 1; id < 255; id++)
            {
                if (world.Get(id) == null) return id;
            }
            throw new InvalidOperationException("Sin números libres");
        }
    }
}
