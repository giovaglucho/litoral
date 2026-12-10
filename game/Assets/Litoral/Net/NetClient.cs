using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using LiteNetLib;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// El cliente de F1 sobre LiteNetLib: se conecta, manda los controles (repetidos, por si se pierde alguno) y avisa
    /// cuando llega la bienvenida o una foto. Con <see cref="SetLag"/> simula internet (demora y pérdida) en la misma PC.
    /// </summary>
    public sealed class NetClient : INetEventListener, IDisposable
    {
        private readonly NetDataWriter writer = new NetDataWriter();
        private readonly List<PlayerSnapshot> snapshot = new List<PlayerSnapshot>();
        private readonly LagSimulator outgoing = new LagSimulator(1);
        private readonly LagSimulator incoming = new LagSimulator(2);
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private NetManager manager;
        private NetPeer server;

        /// <summary>Llegó la bienvenida: número propio y dónde aparecer.</summary>
        public event Action<byte, SpawnPoint> Welcomed;

        /// <summary>Llegó una foto (tick del servidor y todos los personajes; la lista se reusa).</summary>
        public event Action<uint, List<PlayerSnapshot>> SnapshotReceived;

        public event Action<string> Log;

        /// <summary>Llegó la lista de quiénes están (número → nombre).</summary>
        public event Action<IReadOnlyDictionary<byte, string>> RosterReceived;

        /// <summary>Llegó un aviso del servidor.</summary>
        public event Action<string> NoticeReceived;

        /// <summary>F2 parte C: llegó el golpe (el lector está parado después del tipo de mensaje; hay que leerlo ahí).</summary>
        public event Action<NetDataReader> HeistReceived;

        /// <summary>F3 parte B: lo de la policía cambió (turno propio, cupo, respuesta de la mesa, radio).</summary>
        public event Action<PoliceView> PoliceReceived;

        /// <summary>F3 parte C: lo del arresto cambió (lo que hace, lo que le hacen, la entrega, las novedades).</summary>
        public event Action<ArrestView> ArrestReceived;

        public ArrestView Arrest { get; } = new ArrestView();

        /// <summary>F3 parte E: la fama, el grupo y la visita (null hasta que llega el primero: el servidor no los lleva).</summary>
        public CrewView Crew { get; private set; }

        /// <summary>F3 parte B: lo último que mandó el servidor de la policía.</summary>
        public PoliceView Police { get; } = new PoliceView();

        private readonly Dictionary<byte, string> roster = new Dictionary<byte, string>();

        public IReadOnlyDictionary<byte, string> Roster => roster;

        /// <summary>El nombre de un jugador (o "Jugador N" si todavía no llegó la lista).</summary>
        public string NameOf(byte id) => roster.TryGetValue(id, out string name) ? name : $"Jugador {id}";

        public byte Id { get; private set; }
        public bool Connected => server != null && server.ConnectionState == ConnectionState.Connected;
        public bool HasWelcome => Id != 0;

        /// <summary>Ida y vuelta (ms), con la demora simulada incluida.</summary>
        public int RoundTripMs => (server?.RoundTripTime ?? 0) + outgoing.DelayMs + incoming.DelayMs;

        public long BytesSent => manager?.Statistics.BytesSent ?? 0;
        public long BytesReceived => manager?.Statistics.BytesReceived ?? 0;
        public int SimulatedDrops => outgoing.Dropped + incoming.Dropped;

        /// <summary>Internet simulada: <paramref name="roundTripMs"/> de ida y vuelta y <paramref name="lossPercent"/> % perdido.</summary>
        public void SetLag(int roundTripMs, float lossPercent)
        {
            foreach (LagSimulator lag in new[] { outgoing, incoming })
            {
                lag.DelayMs = roundTripMs / 2;
                lag.JitterMs = roundTripMs / 20;
                lag.LossPercent = lossPercent;
            }
        }

        public void Connect(string host, int port, string name = null)
        {
            manager = new NetManager(this) { EnableStatistics = true, AutoRecycle = true, DisconnectTimeout = 5000 };
            // Si el servidor está en la misma PC, el cliente tampoco escucha afuera (así el firewall no pregunta).
            bool local = host == "127.0.0.1" || host == "localhost";
            if (local) manager.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0);
            else manager.Start();
            var hello = new NetDataWriter();
            hello.Put(NetProtocol.ConnectionKey);
            hello.Put(PlayerNames.Clean(name), PlayerNames.MaxLength * 2);
            server = manager.Connect(host, port, hello);
            Log?.Invoke($"Conectando a {host}:{port}");
        }

        public void Poll()
        {
            if (manager == null) return;
            manager.PollEvents();
            double now = clock.Elapsed.TotalSeconds;
            while (incoming.TryPop(now, out byte[] data)) Handle(new NetDataReader(data));
            while (outgoing.TryPop(now, out byte[] data))
            {
                bool reliable = data.Length > 0 && (data[0] == (byte)MessageType.HeistRequest || data[0] == (byte)MessageType.PoliceRequest || data[0] == (byte)MessageType.ArrestRequest || data[0] == (byte)MessageType.CrewRequest);
                if (Connected) server.Send(data, reliable ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Unreliable);
            }
        }

        /// <summary>Manda los controles: <paramref name="newestFirst"/>[k] es el número <paramref name="newest"/> − k.</summary>
        public void SendInputs(uint newest, IReadOnlyList<PlayerCommand> newestFirst)
        {
            if (!Connected || newestFirst.Count == 0) return;
            int count = Math.Min(newestFirst.Count, NetProtocol.InputRedundancy);
            writer.Reset();
            writer.Put((byte)MessageType.Inputs);
            writer.Put(newest);
            writer.Put((byte)count);
            for (int i = 0; i < count; i++) InputCodec.Write(writer, newestFirst[i]);
            if (outgoing.Enabled) outgoing.Push(writer.CopyData(), clock.Elapsed.TotalSeconds);
            else server.Send(writer, DeliveryMethod.Unreliable);
        }

        /// <summary>F2 parte C: pide mover un objeto o cerrar el mueble (confiable; lo decide el servidor).</summary>
        public void SendHeistRequest(in HeistRequest request)
        {
            if (!Connected) return;
            writer.Reset();
            writer.Put((byte)MessageType.HeistRequest);
            request.Write(writer);
            if (outgoing.Enabled) outgoing.Push(writer.CopyData(), clock.Elapsed.TotalSeconds, false);
            else server.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        /// <summary>F3 parte B: un pedido en la mesa de entradas (lo decide el servidor).</summary>
        public void SendPoliceRequest(PoliceRequestKind kind)
        {
            if (!Connected) return;
            writer.Reset();
            PoliceCodec.WriteRequest(writer, kind);
            if (outgoing.Enabled) outgoing.Push(writer.CopyData(), clock.Elapsed.TotalSeconds, false);
            else server.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        /// <summary>F3 parte D: el saldo de la cuenta, una oferta de coima o la respuesta del policía.</summary>
        public void SendArrestRequest(ArrestRequestKind kind, int amount)
        {
            if (!Connected) return;
            writer.Reset();
            ArrestCodec.WriteRequest(writer, kind, amount);
            if (outgoing.Enabled) outgoing.Push(writer.CopyData(), clock.Elapsed.TotalSeconds, false);
            else server.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        /// <summary>F3 parte E: invitar al grupo, contestar una invitación o dejar el grupo.</summary>
        public void SendCrewRequest(CrewRequestKind kind, byte target)
        {
            if (!Connected) return;
            writer.Reset();
            CrewCodec.WriteRequest(writer, kind, target);
            if (outgoing.Enabled) outgoing.Push(writer.CopyData(), clock.Elapsed.TotalSeconds, false);
            else server.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public void Dispose()
        {
            manager?.Stop();
            manager = null;
        }

        void INetEventListener.OnNetworkReceive(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod method)
        {
            if (!incoming.Enabled)
            {
                Handle(reader);
                return;
            }
            byte[] data = reader.GetRemainingBytes();
            // Lo que va por un canal confiable (bienvenida, lista, avisos) se demora, pero no se pierde.
            incoming.Push(data, clock.Elapsed.TotalSeconds, data.Length > 0 && data[0] == (byte)MessageType.Snapshot);
        }

        private void Handle(NetDataReader reader)
        {
            if (reader.AvailableBytes < 1) return;
            switch ((MessageType)reader.GetByte())
            {
                case MessageType.Welcome:
                    Id = reader.GetByte();
                    var spawn = new SpawnPoint(new Vec3(reader.GetFloat(), reader.GetFloat(), reader.GetFloat()), reader.GetFloat());
                    Log?.Invoke($"Bienvenida: sos el jugador {Id}");
                    Welcomed?.Invoke(Id, spawn);
                    break;
                case MessageType.Snapshot:
                    uint tick = SnapshotCodec.Read(reader, snapshot);
                    SnapshotReceived?.Invoke(tick, snapshot);
                    break;
                case MessageType.Roster:
                    roster.Clear();
                    int count = reader.GetByte();
                    for (int i = 0; i < count; i++)
                    {
                        byte id = reader.GetByte();
                        roster[id] = reader.GetString(PlayerNames.MaxLength * 2);
                    }
                    RosterReceived?.Invoke(roster);
                    break;
                case MessageType.Notice:
                    NoticeReceived?.Invoke(reader.GetString(200));
                    break;
                case MessageType.Heist:
                    HeistReceived?.Invoke(reader);
                    break;
                case MessageType.Police:
                    PoliceCodec.Read(reader, Police);
                    PoliceReceived?.Invoke(Police);
                    break;
                case MessageType.Crew:
                    Crew ??= new CrewView();
                    CrewCodec.Read(reader, Crew);
                    break;
                case MessageType.Arrest:
                    ArrestCodec.Read(reader, Arrest);
                    ArrestReceived?.Invoke(Arrest);
                    break;
            }
        }

        void INetEventListener.OnPeerConnected(NetPeer peer) => Log?.Invoke("Conectado al servidor");

        void INetEventListener.OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
        {
            Log?.Invoke($"Desconectado del servidor ({info.Reason})");
            Id = 0;
        }

        void INetEventListener.OnNetworkError(IPEndPoint endPoint, SocketError socketError) =>
            Log?.Invoke($"Error de red: {socketError}");

        void INetEventListener.OnNetworkReceiveUnconnected(IPEndPoint remoteEndPoint, NetPacketReader reader,
            UnconnectedMessageType messageType)
        {
        }

        void INetEventListener.OnNetworkLatencyUpdate(NetPeer peer, int latency)
        {
        }

        void INetEventListener.OnConnectionRequest(ConnectionRequest request) => request.Reject();
    }
}
