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
        private readonly List<CharacterInput> inputs = new List<CharacterInput>();
        private readonly NetDataWriter writer = new NetDataWriter();
        private NetManager manager;

        public NetServer(MovementTuning tuning, float tickDuration) => world = new ServerWorld(tuning, tickDuration);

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
            if (peers.Count >= MaxPlayers) request.Reject();
            else request.AcceptIfKey(NetProtocol.ConnectionKey);
        }

        void INetEventListener.OnPeerConnected(NetPeer peer)
        {
            byte id = FreeId();
            SpawnPoint spawn = SpawnFor?.Invoke(id) ?? default;
            ICharacterCollision body = CreateBody?.Invoke(id, spawn);
            world.Add(id, spawn.Position, spawn.Yaw, body);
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
            Log?.Invoke($"Entró el jugador {id} ({peer}); ahora son {peers.Count}");
        }

        void INetEventListener.OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
        {
            if (!idsByPeer.TryGetValue(peer.Id, out byte id)) return;
            idsByPeer.Remove(peer.Id);
            peers.Remove(peer);
            world.Remove(id);
            RemoveBody?.Invoke(id);
            Log?.Invoke($"Se fue el jugador {id} ({info.Reason}); quedan {peers.Count}");
        }

        void INetEventListener.OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod method)
        {
            if (!idsByPeer.TryGetValue(peer.Id, out byte id) || reader.AvailableBytes < 6) return;
            if ((MessageType)reader.GetByte() != MessageType.Inputs) return;
            uint newest = reader.GetUInt();
            int count = reader.GetByte();
            if (count == 0 || count > NetProtocol.InputRedundancy || reader.AvailableBytes < count * InputCodec.Size) return;
            inputs.Clear();
            for (int i = 0; i < count; i++) inputs.Add(InputCodec.Read(reader));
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
