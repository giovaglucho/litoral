using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.World;
using NUnit.Framework;
using static Litoral.Simulation.Tests.ServerArrestTests;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte D: coima, llamado de refuerzo y barrera en el Paso, en el servidor.</summary>
    public sealed class ServerBribeTests
    {
        /// <summary>Un ladrón rendido y esposado por un policía al lado, con saldo en la cuenta.</summary>
        private static (Game game, ServerPlayer robber, ServerPlayer cop) Detained(int balance)
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            robber.Bag.Upgrade(6, 4);
            robber.Bag.AddCash(8000);
            game.World.ArrestRequest(1, ArrestRequestKind.Balance, balance);
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);
            return (game, robber, cop);
        }

        [Test]
        public void LaCoimaAceptadaLoSueltaConTodoYSaleDeLaCuenta()
        {
            (Game game, ServerPlayer robber, ServerPlayer cop) = Detained(50000);
            Assert.AreEqual(BribeRefusal.None, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 30000));
            float handover = robber.Custody.HandoverTimer;
            game.Run(5f, _ => Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status, "con la oferta esperando, la entrega se frena");
            Assert.AreEqual(handover, robber.Custody.HandoverTimer, 1e-4f);
            Assert.IsTrue(cop.News.Exists(n => n.Kind == ArrestNewsKind.BribeOffered && n.Amount == 30000));

            Assert.AreEqual(BribeRefusal.None, game.World.ArrestRequest(2, ArrestRequestKind.Accept, 0));
            Assert.AreEqual(CustodyStatus.Free, robber.Custody.Status, "libre");
            Assert.AreEqual(8000, robber.Bag.Cash, "conserva la mochila");
            Assert.AreEqual(6, robber.Bag.Grid.Width, "y el equipo");
            Assert.AreEqual(20000, robber.BankBalance, "la coima sale de la cuenta");
            Assert.AreEqual(30000, cop.Duty.ShiftEarnings, "y se suma al turno del policía");
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.BribePaid && n.Amount == 30000));
            Assert.IsTrue(cop.News.Exists(n => n.Kind == ArrestNewsKind.BribeTaken && n.Amount == 30000));
            Assert.AreEqual(1, game.World.Arrests.Bribes);
            game.Run(12f, _ => Idle());
            Assert.IsFalse(robber.Custody.InReport, "no hay entrega después");
        }

        [Test]
        public void RechazadaSigueLaEntregaYLaSegundaTieneQueSerMayor()
        {
            (Game game, ServerPlayer robber, ServerPlayer cop) = Detained(100000);
            Assert.AreEqual(BribeRefusal.None, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 20000));
            Assert.AreEqual(BribeRefusal.Pending, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 30000), "una a la vez");
            game.World.ArrestRequest(2, ArrestRequestKind.Reject, 0);
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.BribeRejected && !n.Bonus));
            Assert.AreEqual(BribeRefusal.NotHigher, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 20000));
            Assert.AreEqual(BribeRefusal.None, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 40000));

            game.Run(10.2f, _ => Idle());
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.BribeRejected && n.Bonus), "no contestó a tiempo");
            Assert.AreEqual(BribeRefusal.NoOffersLeft, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 50000));

            game.Run(8.5f, _ => Idle());
            Assert.IsTrue(robber.Custody.InReport, "cayó preso");
            Assert.AreEqual(100000, robber.BankBalance, "rechazada, la cuenta queda igual");
            Assert.AreEqual(0, robber.Bag.Cash);
        }

        [Test]
        public void LaOfertaTieneQueSerDeAEscalonesYEntrarEnLaCuenta()
        {
            PoliceTuning t = ServerArrestTests.Police();
            Assert.AreEqual(BribeRefusal.BadAmount, BribeRules.Check(t, true, false, 0, 0, 15000, 500000));
            Assert.AreEqual(BribeRefusal.BadAmount, BribeRules.Check(t, true, false, 0, 0, 210000, 500000), "hasta $ 200.000");
            Assert.AreEqual(BribeRefusal.BadAmount, BribeRules.Check(t, true, false, 0, 0, 0, 500000));
            Assert.AreEqual(BribeRefusal.NoFunds, BribeRules.Check(t, true, false, 0, 0, 30000, 25000));
            Assert.AreEqual(BribeRefusal.NotDetained, BribeRules.Check(t, false, false, 0, 0, 10000, 25000));
            Assert.AreEqual(20000, BribeRules.MaxOffer(t, 25000));
            Assert.AreEqual(200000, BribeRules.MaxOffer(t, 900000));
            Assert.AreEqual(0, BribeRules.MaxOffer(t, 9000));

            (Game game, ServerPlayer robber, _) = Detained(5000);
            Assert.AreEqual(BribeRefusal.NoFunds, game.World.ArrestRequest(1, ArrestRequestKind.Offer, 10000));
            Assert.AreEqual(0, robber.BribeAmount);
        }

        [Test]
        public void ConPocosPolicíasYUnaAlarmaLaCiudadPideRefuerzos()
        {
            var game = new Game();
            ServerPlayer neighbor = game.World.Add(3, new Vec3(20f, 0f, 0f), 0f, new TestWorld(), "Vecino");
            Assert.AreEqual(PoliceRefusal.NoCall, game.World.PoliceRequest(3, PoliceRequestKind.Reinforce), "sin alarma no se pide");
            game.World.Police.Alarm(new Vec3(40f, 0f, 0f), "El kiosco", game.World.Now);
            Assert.IsTrue(game.World.Police.CallOpen(game.World.Players));

            Assert.AreEqual(PoliceRefusal.None, game.World.PoliceRequest(3, PoliceRequestKind.Reinforce), "desde donde esté, sin ir a la mesa");
            Assert.IsTrue(neighbor.Duty.OnDuty);
            Assert.IsTrue(neighbor.Role.IsPolice);
            Assert.AreEqual(15f * 60f, neighbor.Duty.ReinforceLeft, 1e-3f);
            Assert.AreEqual(12500, ArrestRules.WithReinforce(ServerArrestTests.Police(), 10000, true), "+25 %");
            Assert.AreEqual(10000, ArrestRules.WithReinforce(ServerArrestTests.Police(), 10000, false));

            game.Cop(4, new Vec3(25f, 0f, 0f));
            Assert.IsFalse(game.World.Police.CallOpen(game.World.Players), "con dos de turno ya no hace falta");
            game.Run(2f, _ => Idle());
            Assert.AreEqual(15f * 60f - 2f, neighbor.Duty.ReinforceLeft, 0.05f, "el bono corre");
        }

        [Test]
        public void LaBarreraBajaFrenaALosLadronesYDejaPasarALosDemas()
        {
            var game = new Game();
            game.World.BodyRadius = 0.35f;
            CityPass pass = game.World.Roles.Passes[0];
            PassBarrier barrier = PassBarrier.ForPass(pass, 1.7f, 1.2f);
            game.World.Police.Barrier = barrier;
            Assert.Greater(barrier.Post.X, 0f, "el poste queda del lado de la Ciudad");

            ServerPlayer cop = game.Cop(2, barrier.Post + new Vec3(5f, 0f, 0f));
            Assert.AreEqual(PoliceRefusal.BarrierFar, game.World.PoliceRequest(2, PoliceRequestKind.Barrier));
            cop.State.Position = barrier.Post;
            Assert.AreEqual(PoliceRefusal.None, game.World.PoliceRequest(2, PoliceRequestKind.Barrier));
            Assert.IsTrue(barrier.Down);

            ServerPlayer robber = game.Robber(1, new Vec3(3f, 0f, 10f));
            ServerPlayer neighbor = game.World.Add(3, new Vec3(3f, 0f, -10f), 0f, new TestWorld(), "Vecino");
            var west = new PlayerCommand(new CharacterInput { MoveForward = 1f, LookYaw = 270f });
            game.Run(3f, id => id == 2 ? Idle() : west);
            Assert.Greater(robber.State.Position.X, 0.3f, "el ladrón no cruza");
            Assert.IsTrue(robber.Watcher.InCity);
            Assert.Less(neighbor.State.Position.X, 0f, "el vecino pasa");

            game.Run(58f, _ => Idle());
            Assert.IsFalse(barrier.Down, "a los 60 s sube");
            Assert.AreEqual(PoliceRefusal.BarrierWait, game.World.PoliceRequest(2, PoliceRequestKind.Barrier), "hay que esperar");
            game.Run(3f, id => id == 1 ? west : Idle());
            Assert.IsFalse(robber.Watcher.InCity, "arriba, el ladrón cruza");
        }

        [Test]
        public void LoNuevoViajaIdaYVuelta()
        {
            (Game game, ServerPlayer robber, ServerPlayer cop) = Detained(70000);
            game.World.ArrestRequest(1, ArrestRequestKind.Offer, 40000);
            var writer = new NetDataWriter();
            ArrestCodec.Write(writer, cop, game.World.Players, 2);
            var reader = new NetDataReader(writer.CopyData());
            reader.GetByte();
            var view = new ArrestView();
            ArrestCodec.Read(reader, view);
            Assert.AreEqual(robber.Id, view.BribeFrom);
            Assert.AreEqual(40000, view.BribeOffer);
            Assert.AreEqual(10f, view.BribeOfferLeft, 0.11f);

            writer.Reset();
            ArrestCodec.Write(writer, robber, game.World.Players, 2);
            reader = new NetDataReader(writer.CopyData());
            reader.GetByte();
            ArrestCodec.Read(reader, view);
            Assert.AreEqual(70000, view.Balance);
            Assert.AreEqual(40000, view.BribeAmount);
            Assert.AreEqual(1, view.BribeOffersLeft);

            writer.Reset();
            ArrestCodec.WriteRequest(writer, ArrestRequestKind.Offer, 50000);
            reader = new NetDataReader(writer.CopyData());
            Assert.AreEqual((byte)MessageType.ArrestRequest, reader.GetByte());
            Assert.AreEqual(ArrestRequestKind.Offer, ArrestCodec.ReadRequest(reader, out int amount));
            Assert.AreEqual(50000, amount);

            game.World.Police.Barrier = PassBarrier.ForPass(game.World.Roles.Passes[0], 1.7f, 1.2f);
            game.World.Police.Barrier.Lower(true, game.World.Police.Barrier.Post, "Poli", ServerArrestTests.Police());
            game.World.Police.Alarm(new Vec3(40f, 0f, 0f), "El kiosco", game.World.Now);
            writer.Reset();
            PoliceCodec.Write(writer, robber, game.World.Police, 1, true);
            reader = new NetDataReader(writer.CopyData());
            reader.GetByte();
            var police = new PoliceView();
            PoliceCodec.Read(reader, police);
            Assert.IsTrue(police.CallOpen);
            Assert.AreEqual(60f, police.BarrierLeft, 0.11f);
        }
    }
}
