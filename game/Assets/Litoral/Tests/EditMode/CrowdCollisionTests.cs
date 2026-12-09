using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte A: los jugadores chocan entre sí, igual en el servidor y en la predicción.</summary>
    public sealed class CrowdCollisionTests
    {
        private const float Dt = 1f / 30f;
        private const float Radius = 0.3f;

        private static CrowdCollision Crowd(int self = 1) => new CrowdCollision(new TestWorld(), Radius) { SelfId = self };

        private static MovementTuning Tuning() => new MovementTuning
        {
            WalkSpeed = 1.5f, JogSpeed = 4f, SprintSpeed = 5.9f, CrouchSpeed = 2.8f, AimWalkSpeed = 2f,
            GroundAcceleration = 20f, GroundDeceleration = 25f, AirAcceleration = 3f, TurnSpeed = 540f,
            JumpSpeed = 5f, Gravity = 18f, MaxFallSpeed = 30f, GroundStickSpeed = 2f,
            StandingHeight = 1.8f, CrouchingHeight = 1.1f,
        };

        [Test]
        public void DeFrenteSeFrenaAlTocarlo()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(1f, 0f, 0f), 1.8f, 2);
            CollisionResult result = crowd.Move(Vec3.Zero, new Vec3(1f, 0f, 0f), 1.8f);
            Assert.AreEqual(0.4f, result.Position.X, 1e-4f, "queda a dos radios del otro");
            Assert.AreEqual(1, crowd.Blocks);
        }

        [Test]
        public void DeCostadoResbala()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(0.6f, 0f, 0f), 1.8f, 2);
            CollisionResult result = crowd.Move(Vec3.Zero, new Vec3(0.5f, 0f, 0.5f), 1.8f);
            Assert.AreEqual(0f, result.Position.X, 1e-4f, "no se mete");
            Assert.AreEqual(0.5f, result.Position.Z, 1e-4f, "lo de costado queda");
        }

        [Test]
        public void AlejarseOPasarLejosNoSeToca()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(0.6f, 0f, 0f), 1.8f, 2);
            Assert.AreEqual(-0.5f, crowd.Move(Vec3.Zero, new Vec3(-0.5f, 0f, 0f), 1.8f).Position.X, 1e-4f);
            crowd.ClearOthers();
            crowd.AddOther(new Vec3(5f, 0f, 0f), 1.8f, 2);
            Assert.AreEqual(1f, crowd.Move(Vec3.Zero, new Vec3(1f, 0f, 0f), 1.8f).Position.X, 1e-4f);
            Assert.AreEqual(0, crowd.Blocks);
        }

        [Test]
        public void ElDeOtroPisoNoChoca()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(0.5f, 3f, 0f), 1.8f, 2);
            Assert.AreEqual(1f, crowd.Move(Vec3.Zero, new Vec3(1f, 0f, 0f), 1.8f).Position.X, 1e-4f);
        }

        [Test]
        public void EncimadosSeSeparanDeAPoco()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(0.2f, 0f, 0f), 1.8f, 2);
            float x = crowd.Move(Vec3.Zero, Vec3.Zero, 1.8f).Position.X;
            Assert.AreEqual(-(0.6f - 0.2f) * CrowdCollision.PushOutFraction, x, 1e-4f, "quieto, lo empuja hacia afuera");
            Assert.AreEqual(0f, crowd.Move(Vec3.Zero, new Vec3(0.3f, 0f, 0f), 1.8f).Position.X, 0.11f, "no puede meterse más");
        }

        [Test]
        public void EnElMismoPuntoCadaUnoSaleParaSuLado()
        {
            CrowdCollision a = Crowd(1);
            a.AddOther(Vec3.Zero, 1.8f, 2);
            CrowdCollision b = Crowd(2);
            b.AddOther(Vec3.Zero, 1.8f, 1);
            float ax = a.Move(Vec3.Zero, Vec3.Zero, 1.8f).Position.X;
            float bx = b.Move(Vec3.Zero, Vec3.Zero, 1.8f).Position.X;
            Assert.Less(ax, 0f);
            Assert.Greater(bx, 0f);
        }

        [Test]
        public void NoSePuedeParadoSiHayOtroEncima()
        {
            CrowdCollision crowd = Crowd();
            crowd.AddOther(new Vec3(0.3f, 0f, 0f), 1.8f, 2);
            Assert.IsFalse(crowd.HasRoom(Vec3.Zero, 1.8f));
            crowd.ClearOthers();
            crowd.AddOther(new Vec3(0.7f, 0f, 0f), 1.8f, 2);
            Assert.IsTrue(crowd.HasRoom(Vec3.Zero, 1.8f));
        }

        [Test]
        public void EnElServidorDosQueSeVanAlEncuentroNoSeAtraviesan()
        {
            MovementTuning tuning = Tuning();
            var world = new ServerWorld(tuning, Dt) { BodyRadius = Radius };
            world.Add(1, new Vec3(-2f, 0f, 0f), 90f, new TestWorld());
            world.Add(2, new Vec3(2f, 0f, 0f), 270f, new TestWorld());
            var east = new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f, LookYaw = 90f }));
            var west = new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f, LookYaw = 270f }));
            for (uint seq = 1; seq <= 60; seq++)
            {
                world.Tick();
                world.ReceiveInputs(1, seq, new List<PlayerCommand> { east });
                world.ReceiveInputs(2, seq, new List<PlayerCommand> { west });
            }
            float gap = world.Get(2).State.Position.X - world.Get(1).State.Position.X;
            Assert.Greater(gap, 2f * Radius - 0.01f, "quedan uno frente al otro");
            Assert.Less(gap, 2f * Radius + 0.05f);
        }

        [Test]
        public void ElServidorChocaContraElOtroDondeLoVeiaLaVentana()
        {
            Assert.Greater(AdvanceTowardsMovedOther(true), 0.3f, "avanza: la ventana lo veía a 2 m");
            Assert.LessOrEqual(AdvanceTowardsMovedOther(false), 0.01f, "sin el momento, choca con donde está ahora");
        }

        /// <summary>El otro estaba a 2 m en la foto del tick 1 y después quedó pegado: cuánto avanza el jugador en 10 ticks.</summary>
        private static float AdvanceTowardsMovedOther(bool withView)
        {
            var world = new ServerWorld(Tuning(), Dt) { BodyRadius = Radius };
            world.Add(1, Vec3.Zero, 90f, new TestWorld());
            world.Add(2, new Vec3(2f, 0f, 0f), 270f, new TestWorld());
            world.Tick();
            world.Snapshot(new List<PlayerSnapshot>());
            uint seen = ServerWorld.ViewTimeOf(world.TickNumber * (double)Dt, Dt);
            world.Get(2).State.Position = new Vec3(0.5f, 0f, 0f);
            var forward = new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f, LookYaw = 90f }))
            {
                HasView = withView, ViewTime = seen,
            };
            for (uint seq = 1; seq <= 10; seq++)
            {
                world.Tick();
                world.ReceiveInputs(1, seq, new List<PlayerCommand> { forward });
            }
            return world.Get(1).State.Position.X;
        }

        [Test]
        public void ElMomentoDeLaVistaViajaEnDosBytesYSeCompleta()
        {
            var command = new PlayerCommand(new CharacterInput { MoveForward = 1f }) { HeldOption = 3, HasView = true, ViewTime = 0x12345 };
            var writer = new NetDataWriter();
            InputCodec.Write(writer, command);
            Assert.AreEqual(InputCodec.Size + InputCodec.ViewSize, writer.Length);
            Assert.IsTrue(InputCodec.TryRead(new NetDataReader(writer.CopyData()), out PlayerCommand read));
            Assert.IsTrue(read.HasView);
            Assert.AreEqual(3, read.HeldOption, "la opción mantenida no se mezcla");
            Assert.AreEqual(0x12345u, ServerWorld.ExpandViewTime(read.ViewTime, (0x12345 + 40) / 16));
            Assert.AreEqual(0x1FFF0u, ServerWorld.ExpandViewTime(0xFFF0, 0x20005 / 16), "da la vuelta");

            var old = new PlayerCommand(new CharacterInput { MoveForward = 1f });
            writer.Reset();
            InputCodec.Write(writer, old);
            Assert.AreEqual(InputCodec.Size, writer.Length, "sin el momento, como antes (las grabaciones viejas siguen andando)");
            Assert.IsTrue(InputCodec.TryRead(new NetDataReader(writer.CopyData()), out read));
            Assert.IsFalse(read.HasView);
        }
    }
}
