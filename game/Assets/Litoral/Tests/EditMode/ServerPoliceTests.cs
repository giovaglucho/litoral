using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte B: la comisaría en el servidor (mesa de entradas, cupo, rol visible, radio de la policía).</summary>
    public sealed class ServerPoliceTests
    {
        private const float Dt = 1f / 30f;
        private static readonly Vec3 Desk = new Vec3(20f, 0f, 0f);

        private static MovementTuning Movement() => new MovementTuning
        {
            WalkSpeed = 1.5f, JogSpeed = 4f, SprintSpeed = 5.9f, CrouchSpeed = 2.8f, AimWalkSpeed = 2f,
            GroundAcceleration = 20f, GroundDeceleration = 25f, AirAcceleration = 3f, TurnSpeed = 540f,
            JumpSpeed = 5f, Gravity = 18f, MaxFallSpeed = 30f, GroundStickSpeed = 2f,
            StandingHeight = 1.8f, CrouchingHeight = 1.1f,
        };

        /// <summary>La Ciudad en X &gt; 0 (como en los tests de red).</summary>
        private static RoleRules Rules() => new RoleRules(
            new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.5f },
            new[] { new CityPass("El Paso", new Vec3(0f, 0f, -50f), new Vec3(0f, 0f, 50f), new Vec3(-10f, 0f, 0f)) });

        private static ServerWorld World(int slots = 2)
        {
            var world = new ServerWorld(Movement(), Dt, Rules());
            world.Police = new ServerPolice(new PoliceTuning
            {
                Slots = slots, DeskDistance = 2f, BagWidth = 4, BagHeight = 2, ShiftCap = 1000000, AlarmMarkMinutes = 10f,
            }, Desk);
            return world;
        }

        [Test]
        public void ElCupoSeRevisaEnElServidorYElRolViajaEnLaFoto()
        {
            ServerWorld world = World(slots: 2);
            for (byte id = 1; id <= 3; id++) world.Add(id, Desk + new Vec3(0f, 0f, id * 0.5f), 0f, new TestWorld());
            Assert.AreEqual(PoliceRefusal.None, world.PoliceRequest(1, PoliceRequestKind.SignUp));
            Assert.AreEqual(PoliceRefusal.None, world.PoliceRequest(2, PoliceRequestKind.SignUp));
            Assert.AreEqual(PoliceRefusal.Full, world.PoliceRequest(3, PoliceRequestKind.SignUp));
            Assert.AreEqual(2, world.PoliceOnDuty);

            var snapshot = new List<PlayerSnapshot>();
            world.Snapshot(snapshot);
            var writer = new NetDataWriter();
            SnapshotCodec.Write(writer, 1, snapshot);
            var reader = new NetDataReader(writer.CopyData());
            reader.GetByte();
            var read = new List<PlayerSnapshot>();
            SnapshotCodec.Read(reader, read);
            Assert.IsTrue(read.Find(p => p.Id == 1).Police, "de uniforme para todos");
            Assert.IsFalse(read.Find(p => p.Id == 3).Police);
        }

        [Test]
        public void LejosDeLaMesaNoSeAnota()
        {
            ServerWorld world = World();
            world.Add(1, Desk + new Vec3(5f, 0f, 0f), 0f, new TestWorld());
            Assert.AreEqual(PoliceRefusal.TooFar, world.PoliceRequest(1, PoliceRequestKind.SignUp));
            Assert.AreEqual(PoliceRefusal.TooFar, world.Get(1).LastPoliceRefusal, "la respuesta queda para mandársela");
        }

        [Test]
        public void SalirDeLaCiudadDeTurnoTerminaElTurnoYLeDevuelveSusCosas()
        {
            ServerWorld world = World();
            world.Add(1, Desk, 270f, new TestWorld());
            ServerPlayer p = world.Get(1);
            p.Bag.AddCash(5000);
            world.PoliceRequest(1, PoliceRequestKind.SignUp);
            Assert.AreEqual(0, p.Bag.Cash);
            p.State.Position = new Vec3(0.5f, 0f, 0f);
            var west = new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f, LookYaw = 270f }));
            for (uint seq = 1; seq <= 30; seq++)
            {
                world.Tick();
                world.ReceiveInputs(1, seq, new List<PlayerCommand> { west });
            }
            Assert.IsFalse(p.Role.InCity);
            Assert.IsFalse(p.Duty.OnDuty);
            Assert.AreEqual(5000, p.Bag.Cash);
        }

        [Test]
        public void LoQueVeCadaUnoDeLaPoliciaIdaYVuelta()
        {
            ServerWorld world = World();
            world.Add(1, Desk, 0f, new TestWorld());
            world.Add(2, Desk + new Vec3(0f, 0f, 1f), 0f, new TestWorld());
            world.PoliceRequest(1, PoliceRequestKind.SignUp);
            world.Police.Alarm(new Vec3(60f, 0f, 30f), "el kiosco", 12.0);

            PoliceView police = RoundTrip(world, 1);
            Assert.IsTrue(police.OnDuty);
            Assert.AreEqual(1, police.OnDutyCount);
            Assert.AreEqual(2, police.Slots);
            Assert.AreEqual(PoliceRequestKind.SignUp, police.LastRequest);
            Assert.AreEqual(1, police.RequestsSeen);
            Assert.AreEqual(1, police.Marks.Count);
            Assert.AreEqual("el kiosco", police.Marks[0].Place);
            Assert.AreEqual(2, police.Log.Count, "quién entró de turno y la alarma");
            StringAssert.Contains("entró de turno", police.Log[0].text);
            StringAssert.Contains("el kiosco", police.Log[1].text);

            PoliceView neighbor = RoundTrip(world, 2);
            Assert.IsFalse(neighbor.OnDuty);
            Assert.AreEqual(1, neighbor.OnDutyCount, "todos ven cuántos hay de turno");
            Assert.AreEqual(0, neighbor.Marks.Count, "las marcas son solo para la policía");
        }

        private static PoliceView RoundTrip(ServerWorld world, byte id)
        {
            var writer = new NetDataWriter();
            PoliceCodec.Write(writer, world.Get(id), world.Police, world.PoliceOnDuty);
            var reader = new NetDataReader(writer.CopyData());
            Assert.AreEqual((byte)MessageType.Police, reader.GetByte());
            var view = new PoliceView();
            PoliceCodec.Read(reader, view);
            Assert.AreEqual(0, reader.AvailableBytes);
            return view;
        }
    }
}
