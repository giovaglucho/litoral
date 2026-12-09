using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>La capa de red de F1 (ADR 0005), sin sockets: mensajes, servidor, predicción, interpolación e internet simulada.</summary>
    public sealed class NetTests
    {
        private const float Dt = 1f / 30f;
        private MovementTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = new MovementTuning
            {
                WalkSpeed = 1.5f, JogSpeed = 4f, SprintSpeed = 5.9f, CrouchSpeed = 2.8f, AimWalkSpeed = 2f,
                GroundAcceleration = 20f, GroundDeceleration = 25f, AirAcceleration = 3f, TurnSpeed = 540f,
                JumpSpeed = 5f, Gravity = 18f, MaxFallSpeed = 30f, GroundStickSpeed = 2f,
                StandingHeight = 1.8f, CrouchingHeight = 1.1f,
            };
        }

        /// <summary>Un recorrido con de todo: trote, giro, carrera con salto, agachado.</summary>
        private static List<CharacterInput> Route()
        {
            var route = new List<CharacterInput>();
            for (int i = 0; i < 90; i++)
            {
                route.Add(InputCodec.Quantize(new CharacterInput
                {
                    MoveForward = 1f, MoveRight = i > 45 ? 0.5f : 0f, LookYaw = i * 2f, Sprint = i > 30,
                    JumpPressed = i == 40, CrouchPressed = i == 70,
                }));
            }
            return route;
        }

        [Test]
        public void LosControlesViajanEnSeisBytesYRedondeadosNoCambian()
        {
            var input = new CharacterInput
            {
                MoveRight = -0.7f, MoveForward = 1f, LookYaw = 359.9f, LookPitch = -12.4f, Sprint = true, JumpPressed = true,
            };
            var writer = new NetDataWriter();
            InputCodec.Write(writer, input);
            Assert.AreEqual(InputCodec.Size, writer.Length);
            CharacterInput read = InputCodec.Read(new NetDataReader(writer.CopyData()));
            Assert.AreEqual(-0.7f, read.MoveRight, 0.01f);
            Assert.AreEqual(1f, read.MoveForward, 0.01f);
            Assert.AreEqual(0f, RemoteBuffer.LerpAngle(359.9f, read.LookYaw, 1f) - 359.9f, 0.01f);
            Assert.IsTrue(read.Sprint && read.JumpPressed && !read.CrouchPressed && !read.Walk);
            CharacterInput again = InputCodec.Quantize(read);
            Assert.AreEqual(read.MoveRight, again.MoveRight);
            Assert.AreEqual(read.LookYaw, again.LookYaw);
        }

        [Test]
        public void LaFotoDeLosPersonajesIdaYVuelta()
        {
            var players = new List<PlayerSnapshot>
            {
                new PlayerSnapshot
                {
                    Id = 3, Position = new Vec3(1.5f, 2f, -3f), Velocity = new Vec3(0f, 4f, 5.9f), FacingYaw = 270f,
                    Stance = Stance.Crouching, Gait = Gait.Crouch, Grounded = false, Aiming = true, AirTime = 0.2f, Jumps = 7,
                    LastInput = 1234, MaskOn = true, Robber = true, InCity = true,
                },
            };
            var writer = new NetDataWriter();
            SnapshotCodec.Write(writer, 99, players);
            var reader = new NetDataReader(writer.CopyData());
            Assert.AreEqual((byte)MessageType.Snapshot, reader.GetByte());
            var read = new List<PlayerSnapshot>();
            Assert.AreEqual(99u, SnapshotCodec.Read(reader, read));
            Assert.AreEqual(1, read.Count);
            PlayerSnapshot p = read[0];
            Assert.AreEqual(3, p.Id);
            Assert.AreEqual(players[0].Position, p.Position);
            Assert.AreEqual(Stance.Crouching, p.Stance);
            Assert.AreEqual(Gait.Crouch, p.Gait);
            Assert.IsFalse(p.Grounded);
            Assert.IsTrue(p.Aiming);
            Assert.AreEqual(7, p.Jumps);
            Assert.AreEqual(1234u, p.LastInput);
            Assert.IsTrue(p.MaskOn && p.Robber && p.InCity);
            Assert.AreEqual(1 + 4 + 1 + 40, writer.Length, "40 bytes por personaje");
        }

        [Test]
        public void SinPerdidasLaPrediccionYElServidorLleganAlMismoLugar()
        {
            var server = new ServerWorld(tuning, Dt);
            server.Add(1, Vec3.Zero, 0f, new TestWorld());
            var client = new CharacterState { FacingYaw = 0f };
            var clientWorld = new TestWorld();
            var prediction = new ClientPrediction();
            foreach (CharacterInput input in Route())
            {
                CharacterMovementSystem.Tick(client, input, tuning, clientWorld, Dt);
                uint seq = prediction.Record(input, client);
                server.Tick();
                server.ReceiveInputs(1, seq, prediction.Recent(NetProtocol.InputRedundancy));
            }
            var snapshot = new List<PlayerSnapshot>();
            server.Snapshot(snapshot);
            Assert.AreEqual(90u, snapshot[0].LastInput);
            Assert.AreEqual(1, snapshot[0].Jumps);
            Assert.IsFalse(prediction.Reconcile(snapshot[0], client, c => Assert.Fail("no debería corregir")));
            Assert.AreEqual(0, prediction.Corrections);
            Assert.AreEqual(client.Position, server.Get(1).State.Position);
        }

        [Test]
        public void ElServidorProcesaCadaControlUnaSolaVezAunqueLleguenRepetidos()
        {
            var server = new ServerWorld(tuning, Dt);
            server.Add(1, Vec3.Zero, 0f, new TestWorld());
            var forward = new PlayerCommand(new CharacterInput { MoveForward = 1f });
            var three = new List<PlayerCommand> { forward, forward, forward };
            Assert.AreEqual(3, server.ReceiveInputs(1, 3, three));
            Assert.AreEqual(1, server.ReceiveInputs(1, 4, three), "solo el 4 es nuevo");
            Assert.AreEqual(0, server.ReceiveInputs(1, 4, three), "repetido");
            Assert.AreEqual(0, server.ReceiveInputs(1, 2, three), "viejo, llegó tarde");
            Assert.AreEqual(4u, server.Get(1).LastInput);
        }

        [Test]
        public void SiSePierdenMasControlesQueLaRedundanciaElClienteSeCorrigeAlEstadoDelServidor()
        {
            var server = new ServerWorld(tuning, Dt);
            server.Add(1, Vec3.Zero, 0f, new TestWorld());
            var client = new CharacterState();
            var clientWorld = new TestWorld();
            var prediction = new ClientPrediction();
            var snapshot = new List<PlayerSnapshot>();
            List<CharacterInput> route = Route();
            for (int i = 0; i < route.Count; i++)
            {
                CharacterMovementSystem.Tick(client, route[i], tuning, clientWorld, Dt);
                uint seq = prediction.Record(route[i], client);
                server.Tick();
                bool lost = i >= 20 && i < 30; // 10 paquetes seguidos perdidos: más que los 6 que se repiten
                if (!lost) server.ReceiveInputs(1, seq, prediction.Recent(NetProtocol.InputRedundancy));
                if (i % 3 == 2 && !lost)
                {
                    server.Snapshot(snapshot);
                    prediction.Reconcile(snapshot[0], client,
                        c => CharacterMovementSystem.Tick(client, c.Input, tuning, clientWorld, Dt));
                }
            }
            Assert.Greater(server.Get(1).LostInputs, 0);
            Assert.Greater(prediction.Corrections, 0, "hubo que corregir");
            Assert.AreEqual(server.Get(1).State.Position.X, client.Position.X, 0.001f, "terminan en el mismo lugar");
            Assert.AreEqual(server.Get(1).State.Position.Z, client.Position.Z, 0.001f);
        }

        [Test]
        public void ElTopeDeControlesPorSegundoFrenaAlQueMandaDeMas()
        {
            var server = new ServerWorld(tuning, Dt);
            server.Add(1, Vec3.Zero, 0f, new TestWorld());
            var forward = new PlayerCommand(new CharacterInput { MoveForward = 1f });
            var six = new List<PlayerCommand> { forward, forward, forward, forward, forward, forward };
            int processed = 0;
            uint seq = 0;
            for (int tick = 0; tick < 30; tick++) // un segundo mandando 6 controles nuevos por tick (180 por segundo)
            {
                server.Tick();
                seq += 6;
                processed += server.ReceiveInputs(1, seq, six);
            }
            Assert.LessOrEqual(processed, NetProtocol.MaxInputsPerSecond + 10);
        }

        [Test]
        public void ElOtroSeDibujaEntreLasDosFotosQueRodeanElMomento()
        {
            var buffer = new RemoteBuffer();
            buffer.Add(1.0, new PlayerSnapshot { Position = new Vec3(0f, 0f, 0f), FacingYaw = 350f, Jumps = 1 });
            buffer.Add(1.1, new PlayerSnapshot { Position = new Vec3(1f, 0f, 2f), FacingYaw = 10f, Jumps = 2 });
            Assert.IsTrue(buffer.Sample(1.05, out PlayerSnapshot mid));
            Assert.AreEqual(0.5f, mid.Position.X, 1e-4f);
            Assert.AreEqual(1f, mid.Position.Z, 1e-4f);
            Assert.AreEqual(0f, ((mid.FacingYaw % 360f) + 360f) % 360f, 1e-3f, "gira por el camino corto");
            Assert.AreEqual(1, mid.Jumps);
            Assert.IsTrue(buffer.Sample(5.0, out PlayerSnapshot late));
            Assert.AreEqual(1f, late.Position.X, "sin fotos nuevas se queda en la última");
        }

        [Test]
        public void LaInternetSimuladaDemoraYPierde()
        {
            var lag = new LagSimulator(7) { DelayMs = 75, LossPercent = 2f };
            int arrived = 0;
            for (int i = 0; i < 1000; i++) lag.Push(new byte[] { 1 }, 0.0);
            Assert.IsFalse(lag.TryPop(0.07, out _), "antes de 75 ms no llega nada");
            while (lag.TryPop(0.08, out _)) arrived++;
            Assert.AreEqual(1000, arrived + lag.Dropped);
            Assert.That(lag.Dropped, Is.InRange(5, 40), "alrededor del 2 %");
        }

        [Test]
        public void LaHoraDelServidorSeAcomodaDeAPoco()
        {
            var clock = new ServerClockEstimate();
            clock.Observe(10.0);
            clock.Advance(0.1);
            Assert.AreEqual(10.1, clock.Time, 1e-9);
            clock.Observe(10.2);
            Assert.AreEqual(10.11, clock.Time, 1e-9);
            clock.Observe(20.0);
            Assert.AreEqual(20.0, clock.Time, 1e-9, "si se va lejos, salta");
        }
            /// <summary>El Paso: la Ciudad queda en X &gt; 0 (afuera, X &lt; 0).</summary>
        private static RoleRules Rules(System.Func<Vec3, bool> blocked = null) => new RoleRules(
            new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.5f },
            new[] { new CityPass("El Paso", new Vec3(0f, 0f, -50f), new Vec3(0f, 0f, 50f), new Vec3(-10f, 0f, 0f)) }, blocked);

        private static PlayerCommand Command(float forward = 0f, bool mask = false, float yaw = 90f) =>
            new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = forward, LookYaw = yaw })) { MaskHeld = mask };

        private static int Feed(ServerWorld world, byte id, ref uint seq, PlayerCommand command, int ticks)
        {
            int processed = 0;
            for (int i = 0; i < ticks; i++)
            {
                world.Tick();
                processed += world.ReceiveInputs(id, ++seq, new List<PlayerCommand> { command });
            }
            return processed;
        }

        [Test]
        public void ElComandoConViajeYPasamontanasIdaYVuelta()
        {
            var command = new PlayerCommand(new CharacterInput { MoveForward = 1f, Sprint = true })
            {
                MaskHeld = true, Teleport = true, TeleportPosition = new Vec3(10f, 2f, -3f), TeleportYaw = 45f, TeleportFirst = true, HeldOption = 2,
            };
            var writer = new NetDataWriter();
            InputCodec.Write(writer, command);
            Assert.AreEqual(InputCodec.Size + InputCodec.TeleportSize, writer.Length);
            Assert.IsTrue(InputCodec.TryRead(new NetDataReader(writer.CopyData()), out PlayerCommand read));
            Assert.IsTrue(read.MaskHeld && read.Teleport && read.TeleportFirst && read.Input.Sprint);
            Assert.AreEqual(command.TeleportPosition, read.TeleportPosition);
            Assert.AreEqual(45f, read.TeleportYaw);
            Assert.AreEqual(2, read.HeldOption);
            byte[] cut = writer.CopyData();
            System.Array.Resize(ref cut, cut.Length - 3);
            Assert.IsFalse(InputCodec.TryRead(new NetDataReader(cut), out _), "cortado: no se usa");
        }

        [Test]
        public void ElServidorSoloAceptaViajesALugaresPermitidos()
        {
            var world = new ServerWorld(tuning, Dt) { TeleportAllowed = p => (p - new Vec3(100f, 0f, 0f)).Length < 2f };
            world.Add(1, Vec3.Zero, 0f, new TestWorld());
            uint seq = 0;
            PlayerCommand trip = Command();
            trip.Teleport = true;
            trip.TeleportPosition = new Vec3(500f, 0f, 0f);
            Feed(world, 1, ref seq, trip, 1);
            Assert.AreEqual(0f, world.Get(1).State.Position.X, 0.01f, "lugar no permitido: se queda");
            Assert.AreEqual(1, world.Get(1).RefusedTeleports);
            trip.TeleportPosition = new Vec3(100f, 0f, 0f);
            trip.TeleportYaw = 180f;
            Feed(world, 1, ref seq, trip, 1);
            Assert.AreEqual(100f, world.Get(1).State.Position.X, 0.01f);
            Assert.AreEqual(180f, world.Get(1).State.FacingYaw);
            Assert.AreEqual(100f, world.Get(1).Spawn.X, "ahí reaparece si se cae");
        }

        [Test]
        public void SiSeCaeDelMapaVuelveASuLugar()
        {
            var world = new ServerWorld(tuning, Dt) { RespawnBelowY = -5f };
            world.Add(1, new Vec3(3f, -4.9f, 0f), 0f, new FallingWorld());
            uint seq = 0;
            Feed(world, 1, ref seq, Command(), 30);
            Assert.Greater(world.Get(1).State.Position.Y, -5f);
            Assert.AreEqual(3f, world.Get(1).State.Position.X, 0.01f);
        }

        [Test]
        public void ConPasamontanasAlCruzarALaCiudadEsLadronYAlSalirDejaDeSerlo()
        {
            var world = new ServerWorld(tuning, Dt, Rules());
            var events = new List<RoleEvent>();
            world.RoleChanged += (p, e) => events.Add(e);
            world.Add(1, new Vec3(-3f, 0f, 0f), 90f, new TestWorld());
            ServerPlayer player = world.Get(1);
            Assert.IsFalse(player.Role.InCity);
            uint seq = 0;
            Feed(world, 1, ref seq, Command(mask: true), 40); // quieto, 1,3 s manteniendo la P
            Assert.IsTrue(player.Role.MaskOn);
            Assert.IsFalse(player.Role.IsRobber, "fuera de la Ciudad no hay roles");
            Feed(world, 1, ref seq, Command(forward: 1f), 60); // trota hacia X positivo: cruza el Paso
            Assert.IsTrue(player.Role.InCity);
            Assert.IsTrue(player.Role.IsRobber);
            Assert.Contains(RoleEvent.BecameRobber, events);
            var snapshot = new List<PlayerSnapshot>();
            world.Snapshot(snapshot);
            Assert.IsTrue(snapshot[0].MaskOn && snapshot[0].Robber && snapshot[0].InCity);
            Feed(world, 1, ref seq, Command(forward: 1f, yaw: 270f), 90); // vuelve a salir
            Assert.IsFalse(player.Role.InCity);
            Assert.IsFalse(player.Role.IsRobber);
        }

        [Test]
        public void EnLaZonaSeguraNoSePonePasamontanas()
        {
            var world = new ServerWorld(tuning, Dt, Rules(p => p.X < -1f));
            world.Add(1, new Vec3(-3f, 0f, 0f), 90f, new TestWorld());
            uint seq = 0;
            Feed(world, 1, ref seq, Command(mask: true), 60);
            Assert.IsFalse(world.Get(1).Role.MaskOn);
        }

        [Test]
        public void LosNombresSeLimpianYNoSeRepiten()
        {
            Assert.AreEqual("Juan Pérez", PlayerNames.Clean("  Juan   Pérez!! "));
            Assert.AreEqual("Jugador", PlayerNames.Clean("<>"));
            Assert.AreEqual(PlayerNames.MaxLength, PlayerNames.Clean("Abcdefghijklmnopqrstuvwxyz").Length);
            Assert.AreEqual("Juan 2", PlayerNames.Unique("Juan", new[] { "juan" }));
            Assert.AreEqual("Juan 3", PlayerNames.Unique("Juan", new[] { "Juan", "Juan 2" }));
            Assert.AreEqual("Ana", PlayerNames.Unique("Ana", new[] { "Juan" }));
        }

        /// <summary>Un mundo sin piso: todo cae.</summary>
        private sealed class FallingWorld : ICharacterCollision
        {
            public CollisionResult Move(Vec3 from, Vec3 displacement, float height) => new CollisionResult(from + displacement, false, false);
            public bool HasRoom(Vec3 feet, float height) => true;
        }
    }
}
