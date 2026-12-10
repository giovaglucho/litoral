using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Groups;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.World;
using NUnit.Framework;
using static Litoral.Simulation.Tests.ServerArrestTests;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte E: fama por delitos, grupos de hasta 3 y el rastrillaje, en el servidor.</summary>
    public sealed class ServerCrewTests
    {
        private static Game WithCrews(float visitSeconds = 2400f)
        {
            var game = new Game();
            game.World.Crews = new ServerCrews(CrewBookTests.Fame(), new CrewTuning
            {
                MaxSize = 3, InviteDistance = 3f, InviteSeconds = 15f, VisitSeconds = visitSeconds, VisitWarnSeconds = visitSeconds / 4f,
            });
            return game;
        }

        private static ServerPlayer Neighbor(Game game, byte id, Vec3 at)
        {
            ServerPlayer p = game.World.Add(id, at, 0f, new TestWorld(), $"Vecino {id}");
            p.Role.Restore(true, false, false);
            return p;
        }

        private static PlayerCommand Mask() => new PlayerCommand(default) { MaskHeld = true };

        [Test]
        public void ElGrupoSeArmaCercaYConElMismoRolYLaFamaArrancaSegunElGrupo()
        {
            Game game = WithCrews();
            ServerPlayer a = Neighbor(game, 1, new Vec3(10f, 0f, 0f));
            ServerPlayer b = Neighbor(game, 2, new Vec3(11.5f, 0f, 0f));
            ServerPlayer c = Neighbor(game, 3, new Vec3(10f, 0f, 1.5f));
            ServerPlayer solo = Neighbor(game, 4, new Vec3(30f, 0f, 20f));
            ServerPlayer robber = game.Robber(5, new Vec3(9f, 0f, -1f));
            ServerWorld world = game.World;

            Assert.AreEqual(CrewRefusal.TooFar, world.CrewRequest(1, CrewRequestKind.Invite, 4));
            Assert.AreEqual(CrewRefusal.OtherRole, world.CrewRequest(1, CrewRequestKind.Invite, 5), "vecino con ladrón no");
            Assert.AreEqual(CrewRefusal.None, world.CrewRequest(1, CrewRequestKind.Invite, 2));
            Assert.AreEqual(CrewRefusal.None, world.CrewRequest(2, CrewRequestKind.Accept, 0));
            Assert.AreEqual(CrewRefusal.None, world.CrewRequest(1, CrewRequestKind.Invite, 3));
            Assert.AreEqual(CrewRefusal.None, world.CrewRequest(3, CrewRequestKind.Accept, 0));
            Assert.AreEqual(3, world.Crews.Book.SizeOf(2));
            Assert.AreEqual(1, b.CrewRequestsSeen);

            // Todos se ponen el pasamontañas: el grupo de 3 arranca en 1, el que va solo en 4.
            game.Run(1.3f, id => id == 5 ? Idle() : Mask());
            Assert.IsTrue(a.Role.IsRobber && solo.Role.IsRobber);
            Assert.AreEqual(1, a.Fame.Level);
            Assert.AreEqual(1, c.Fame.Level);
            Assert.AreEqual(4, solo.Fame.Level);

            // Uno deja el grupo a mitad de la visita: la fama que tiene no cambia.
            Assert.AreEqual(CrewRefusal.None, world.CrewRequest(3, CrewRequestKind.Leave, 0));
            Assert.AreEqual(2, world.Crews.Book.SizeOf(1));
            Assert.AreEqual(1, c.Fame.Level);
        }

        [Test]
        public void LaFamaSubePorDelitosElCorteDeArrestoSumaYCaerLaVuelveAlArranque()
        {
            Game game = WithCrews();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            ServerPlayer friend = game.Robber(3, new Vec3(10f, 0f, 1.2f));
            ServerCrews crews = game.World.Crews;
            Assert.AreEqual(4, robber.Fame.Level, "solo arranca en 4");

            crews.Crime(robber, 3f, "abrió la caja fuerte");
            crews.Crime(cop, 3f, "nada: no es ladrón");
            Assert.AreEqual(31f, robber.Fame.Points);
            Assert.AreEqual(28f, cop.Fame.Points, "el policía no suma");

            // Lo esposan y el amigo le corta el arresto: el amigo suma 5.
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);
            game.Run(3.3f, id => id == 3 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Free, robber.Custody.Status, "le cortaron el arresto");
            Assert.AreEqual(33f, friend.Fame.Points);

            // Ahora cae de verdad: el parte trae la fama de antes y la de después.
            crews.Crime(robber, 15f, "dos golpes");
            Assert.AreEqual(5, robber.Fame.Level);
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            game.Run(8.2f, _ => Idle());
            Assert.IsTrue(robber.Custody.InReport);
            Assert.AreEqual(5, robber.Custody.Report.FameBefore);
            Assert.AreEqual(4, robber.Custody.Report.FameAfter);
            Assert.AreEqual(4, robber.Fame.Level);
            Assert.AreEqual(1, robber.LevelUps);
        }

        [Test]
        public void ElRastrillajeSacaAlLadronConElParteAlPoliciaDelTurnoYAlVecinoConTodo()
        {
            Game game = WithCrews(visitSeconds: 5f);
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(20f, 0f, 0f));
            ServerPlayer neighbor = Neighbor(game, 3, new Vec3(14f, 0f, 4f));
            ServerPlayer outside = game.World.Add(4, new Vec3(-20f, 0f, 0f), 0f, new TestWorld(), "Afuera");
            ServerPlayer safe = Neighbor(game, 5, new Vec3(10f, 0f, 45f));
            game.World.Crews.SafeZone = v => v.Z > 40f; // como el Parador: Ciudad para los roles, pero ahí la visita no corre
            robber.Bag.Upgrade(6, 4);
            robber.Bag.AddCash(3000);
            neighbor.Bag.AddCash(700);
            cop.Duty.ShiftEarnings = 9000;
            game.World.Crews.Crime(robber, 4f, "un golpe");

            game.Run(4f, _ => Idle());
            Assert.That(robber.VisitLeft, Is.InRange(0.5f, 1.5f));
            Assert.IsFalse(outside.Role.InCity);
            Assert.AreEqual(5f, outside.VisitLeft, "afuera de la Ciudad el reloj no corre");

            game.Run(1.2f, _ => Idle());
            Assert.IsTrue(robber.Custody.InReport, "el ladrón cae");
            Assert.AreEqual(ArrestReason.Sweep, robber.Custody.Report.Reason);
            Assert.IsTrue(robber.Custody.Report.KeptEquipment);
            Assert.AreEqual(3000, robber.Custody.Report.LostValue);
            Assert.AreEqual(0, robber.Bag.Cash);
            Assert.AreEqual(6, robber.Bag.Grid.Width, "conserva la mochila comprada");
            Assert.AreEqual(4, robber.Custody.Report.FameAfter);
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.Arrested && n.Report.Reason == ArrestReason.Sweep));

            Assert.IsFalse(cop.Duty.OnDuty, "el policía termina el turno");
            Assert.IsFalse(cop.Role.IsPolice);
            Assert.AreEqual(9000, cop.Duty.PendingPay, "lo ganado le queda para cobrar");

            Assert.AreEqual(700, neighbor.Bag.Cash, "el vecino sale con todo");
            Assert.AreEqual(1, neighbor.SweepCount);
            Assert.AreEqual(0, outside.SweepCount);
            Assert.AreEqual(0, safe.SweepCount, "en la zona segura no hay rastrillaje");
            Assert.IsFalse(safe.Visiting);

            game.Run(2f, _ => Idle());
            Assert.AreEqual(1, neighbor.SweepCount, "una sola vez hasta que salga");
        }

        [Test]
        public void ElQueEntraDeTurnoDejaElGrupo()
        {
            Game game = WithCrews();
            Neighbor(game, 1, new Vec3(30.5f, 0f, 0f));
            Neighbor(game, 2, new Vec3(31.5f, 0f, 0f));
            game.World.CrewRequest(1, CrewRequestKind.Invite, 2);
            game.World.CrewRequest(2, CrewRequestKind.Accept, 0);
            Assert.AreEqual(2, game.World.Crews.Book.SizeOf(1));
            Assert.AreEqual(PoliceRefusal.None, game.World.PoliceRequest(1, PoliceRequestKind.SignUp));
            Assert.AreEqual(1, game.World.Crews.Book.SizeOf(2), "la policía juega sola");
            Assert.AreEqual(CrewRefusal.OtherRole, game.World.CrewRequest(2, CrewRequestKind.Invite, 1));
        }

        [Test]
        public void ElMensajeDelGrupoIdaYVuelta()
        {
            Game game = WithCrews();
            ServerPlayer a = Neighbor(game, 1, new Vec3(10f, 0f, 0f));
            Neighbor(game, 2, new Vec3(11f, 0f, 0f));
            Neighbor(game, 3, new Vec3(10f, 0f, 1f));
            game.World.CrewRequest(1, CrewRequestKind.Invite, 2);
            game.World.CrewRequest(2, CrewRequestKind.Accept, 0);
            game.World.CrewRequest(1, CrewRequestKind.Invite, 3);
            game.Run(2f, _ => Idle());

            var w = new NetDataWriter();
            CrewCodec.Write(w, a, game.World.Crews);
            var r = new NetDataReader(w.CopyData());
            Assert.AreEqual((byte)MessageType.Crew, r.GetByte());
            var view = new CrewView();
            CrewCodec.Read(r, view);
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, view.Members);
            Assert.AreEqual(2, view.FameLevel, "vecino en pareja: muestra la fama con que arrancaría (2)");
            Assert.AreEqual(2, view.FameGroupSize);
            CollectionAssert.IsEmpty(view.Grouped, "nadie más está en otro grupo");
            Assert.AreEqual(3, view.InvitedTo);
            Assert.AreEqual(2398, view.VisitLeft);
            Assert.AreEqual(2400, view.VisitSeconds);
            Assert.IsTrue(view.InCity);
            Assert.IsTrue(view.InGroup(2));
            Assert.IsFalse(view.InGroup(3));

            var w3 = new NetDataWriter();
            CrewCodec.Write(w3, game.World.Get(3), game.World.Crews);
            var r3 = new NetDataReader(w3.CopyData());
            r3.GetByte();
            var view3 = new CrewView();
            CrewCodec.Read(r3, view3);
            CollectionAssert.AreEquivalent(new byte[] { 1, 2 }, view3.Grouped, "el tercero ve que 1 y 2 ya tienen grupo");
            Assert.AreEqual(4, view3.FameLevel, "solo arrancaría en 4");

            var req = new NetDataWriter();
            CrewCodec.WriteRequest(req, CrewRequestKind.Invite, 7);
            var rr = new NetDataReader(req.CopyData());
            Assert.AreEqual((byte)MessageType.CrewRequest, rr.GetByte());
            Assert.AreEqual(CrewRequestKind.Invite, CrewCodec.ReadRequest(rr, out byte target));
            Assert.AreEqual(7, target);
        }
    }
}
