using System;
using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte C: el arresto entre jugadores en el servidor (rendirse, esposar, reducir, cortar, la entrega y el pago).</summary>
    public sealed class ServerArrestTests
    {
        internal const float Dt = 1f / 30f;

        private static MovementTuning Movement() => new MovementTuning
        {
            WalkSpeed = 1.5f, JogSpeed = 4f, SprintSpeed = 5.9f, CrouchSpeed = 2.8f, AimWalkSpeed = 2f,
            GroundAcceleration = 20f, GroundDeceleration = 25f, AirAcceleration = 3f, TurnSpeed = 540f,
            JumpSpeed = 5f, Gravity = 18f, MaxFallSpeed = 30f, GroundStickSpeed = 2f,
            StandingHeight = 1.8f, CrouchingHeight = 1.1f,
        };

        private static RoleRules Rules() => new RoleRules(
            new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.5f },
            new[] { new CityPass("El Paso", new Vec3(0f, 0f, -50f), new Vec3(0f, 0f, 50f), new Vec3(-10f, 0f, 0f)) });

        internal static PoliceTuning Police() => new PoliceTuning
        {
            Slots = 4, DeskDistance = 2f, BagWidth = 4, BagHeight = 3, ShiftCap = 1000000, AlarmMarkMinutes = 5f,
            ReachDistance = 1.8f, CuffSeconds = 2f, ReduceSeconds = 5f, HandoverSeconds = 8f, CutSeconds = 3f,
            OrderRange = 15f, OrderSeconds = 20f, OrderBonus = 0.2f, OrderCooldown = 3f,
            ArrestPayMin = 9000, ArrestPayMax = 15000, SeizePay = 4000,
            BribeStep = 10000, BribeMax = 200000, BribeAnswerSeconds = 10f, BribeOffers = 2,
            ReinforceBelow = 2, ReinforceBonus = 0.25f, ReinforceMinutes = 15f,
            BarrierDistance = 2.5f, BarrierSeconds = 60f, BarrierCooldown = 180f,
        };

        private static CustodyTuning Custody() => new CustodyTuning
        {
            MaxHealth = 100f, SurrenderSeconds = 1f, HandsDownSeconds = 1f, CancelSpeed = 0.6f, DownedSeconds = 30f,
            SurrenderFromDownSeconds = 1.5f, ReviveHealth = 30f, ReportSeconds = 2.5f, RespawnSeconds = 5f, AutoChooseSeconds = 12f,
        };

        internal sealed class Game
        {
            public readonly ServerWorld World;
            private readonly Dictionary<byte, uint> seq = new Dictionary<byte, uint>();

            public Game()
            {
                World = new ServerWorld(Movement(), Dt, Rules()) { Arrests = new ServerArrests(Police(), Custody(), seed: 5) };
                World.Police = new ServerPolice(Police(), new Vec3(30f, 0f, 0f));
            }

            public ServerPlayer Robber(byte id, Vec3 at)
            {
                ServerPlayer p = World.Add(id, at, 0f, new TestWorld(), $"Ladrón {id}");
                p.Role.Restore(true, true, true);
                return p;
            }

            public ServerPlayer Cop(byte id, Vec3 at)
            {
                ServerPlayer p = World.Add(id, at, 0f, new TestWorld(), $"Poli {id}");
                p.Role.BecomePolice();
                p.Duty.OnDuty = true;
                return p;
            }

            /// <summary>Corre <paramref name="seconds"/> con un comando por jugador por tick.</summary>
            public void Run(float seconds, Func<byte, PlayerCommand> command)
            {
                int ticks = (int)Math.Round(seconds / Dt);
                for (int i = 0; i < ticks; i++)
                {
                    World.Tick();
                    foreach (ServerPlayer p in new List<ServerPlayer>(World.Players))
                    {
                        seq.TryGetValue(p.Id, out uint s);
                        seq[p.Id] = ++s;
                        World.ReceiveInputs(p.Id, s, new List<PlayerCommand> { command(p.Id) });
                    }
                }
            }
        }

        internal static PlayerCommand Idle() => new PlayerCommand(default);
        internal static PlayerCommand HoldX() => new PlayerCommand(default) { SurrenderHeld = true };
        internal static PlayerCommand HoldE() => new PlayerCommand(default) { ArrestHeld = true };

        [Test]
        public void ElRendidoSeEsposaEsperaLaEntregaYCaeConservandoElEquipo()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            robber.Bag.Upgrade(6, 4);
            robber.Bag.AddCash(8000);

            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            Assert.AreEqual(CustodyStatus.Surrendered, robber.Custody.Status, "manos arriba");

            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status, "esposado, esperando la entrega");
            Assert.AreEqual(8000, robber.Bag.Cash, "todavía no se le secuestró nada: lo pueden rescatar");

            game.Run(8.2f, _ => Idle());
            Assert.IsTrue(robber.Custody.InReport, "cayó preso: ve el parte");
            Assert.AreEqual(ArrestReason.Surrendered, robber.Custody.Report.Reason);
            Assert.IsTrue(robber.Custody.Report.KeptEquipment);
            Assert.AreEqual(8000, robber.Custody.Report.LostValue);
            Assert.AreEqual(0, robber.Bag.Cash, "se le secuestró la mochila");
            Assert.AreEqual(6, robber.Bag.Grid.Width, "rendido conserva la mochila comprada");
            Assert.That(cop.Duty.ShiftEarnings, Is.InRange(9000 + 4000, 15000 + 4000), "arresto más secuestro de la mochila");
            Assert.AreEqual(1, game.World.Arrests.Arrests);
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.Arrested && n.Other == "Poli 2"));
            Assert.IsTrue(cop.News.Exists(n => n.Kind == ArrestNewsKind.ArrestPaid && n.Amount == cop.Duty.ShiftEarnings));
        }

        [Test]
        public void ConLasManosArribaNoSeMueveAunqueMandeCaminar()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            game.Run(1.3f, _ => HoldX());
            Vec3 before = robber.State.Position;
            game.Run(1f, _ => new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f })));
            Assert.Less((robber.State.Position - before).HorizontalLength, 0.01f);
        }

        [Test]
        public void ReducirSinRendirseEsMasLargoSeCortaSiSeAlejaYPierdeElEquipo()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            robber.Bag.Upgrade(6, 4);

            game.Run(3f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(ArrestKind.Reduce, cop.Hold.Kind);
            Assert.AreEqual(CustodyStatus.Free, robber.Custody.Status, "reducir tarda más que esposar a un rendido");
            robber.State.Position = new Vec3(16f, 0f, 0f); // se le escapó
            game.Run(0.2f, id => id == 2 ? HoldE() : Idle());
            Assert.IsNull(cop.Hold);
            Assert.AreEqual(1, game.World.Arrests.Escapes);
            Assert.IsTrue(robber.News.Exists(n => n.Kind == ArrestNewsKind.GotAway));

            robber.State.Position = new Vec3(10f, 0f, 0f);
            game.Run(5.2f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);
            game.Run(8.2f, _ => Idle());
            Assert.AreEqual(ArrestReason.Caught, robber.Custody.Report.Reason);
            Assert.IsFalse(robber.Custody.Report.KeptEquipment);
            Assert.AreEqual(5, robber.Bag.Grid.Width, "sin rendirse pierde el equipo: vuelve a la mochila de arranque");
            Assert.That(cop.Duty.ShiftEarnings, Is.InRange(9000, 15000), "mochila vacía: no hay pago por secuestro");
        }

        [Test]
        public void OtroLadronCortaElArrestoYElPoliciaSeEntera()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            ServerPlayer friend = game.Robber(3, new Vec3(10f, 0f, 1.3f));
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);

            game.Run(3.2f, id => id == 3 ? HoldE() : Idle());
            Assert.AreEqual(CustodyStatus.Free, robber.Custody.Status, "le cortaron el arresto");
            Assert.AreEqual(1, game.World.Arrests.Cuts);
            Assert.IsTrue(cop.News.Exists(n => n.Kind == ArrestNewsKind.CutLost && n.Other2 == "Ladrón 3"));
            game.Run(9f, _ => Idle());
            Assert.IsFalse(robber.Custody.InReport, "ya no lo entregan");
            Assert.AreEqual(0, cop.Duty.ShiftEarnings);
        }

        [Test]
        public void ElRenditeLlegaALosLadronesCercaYPagaMas()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer far = game.Robber(3, new Vec3(40f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(18f, 0f, 0f));
            game.Run(0.1f, id => id == 2 ? new PlayerCommand(default) { OrderPressed = true } : Idle());
            Assert.Greater(robber.OrderTimer, 19f);
            Assert.AreEqual(0f, far.OrderTimer, "lejos no lo escucha");
            Assert.IsTrue(cop.News.Exists(n => n.Kind == ArrestNewsKind.OrderGiven && n.Amount == 1));

            PoliceTuning t = Police();
            Assert.AreEqual(9000, ArrestRules.ArrestPay(t, 0.0, false));
            Assert.AreEqual(10800, ArrestRules.ArrestPay(t, 0.0, true), "+20 % con la orden de rendirse");
            Assert.AreEqual(18000, ArrestRules.ArrestPay(t, 1.0, true));
        }

        [Test]
        public void DesconectarseEsposadoEsCaerPresoYElPoliciaCobra()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            robber.Bag.AddCash(3000);
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(2.2f, id => id == 2 ? HoldE() : Idle());
            game.World.Leaving(1);
            game.World.Remove(1);
            Assert.That(cop.Duty.ShiftEarnings, Is.InRange(13000, 19000));
        }

        [Test]
        public void ElMensajeDelArrestoIdaYVuelta()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            game.Cop(2, new Vec3(11.2f, 0f, 0f));
            robber.Bag.AddCash(2500);
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(1f, id => id == 2 ? HoldE() : Idle());

            var view = new ArrestView();
            RoundTrip(robber, game, view);
            Assert.AreEqual(ArrestKind.Cuff, view.Suffering, "ve que lo están esposando");
            Assert.AreEqual(2, view.SufferingFrom);
            Assert.That(view.SufferingProgress, Is.InRange(0.3f, 0.7f));

            game.Run(1.2f, id => id == 2 ? HoldE() : Idle());
            game.Run(8.2f, _ => Idle());
            RoundTrip(robber, game, view);
            Assert.AreEqual(CustodyStatus.Cuffed, view.Status);
            ArrestNews arrested = view.News.Find(n => n.Kind == ArrestNewsKind.Arrested);
            Assert.IsNotNull(arrested);
            Assert.AreEqual(2500, arrested.Report.LostCash);
            Assert.AreEqual(ArrestReason.Surrendered, arrested.Report.Reason);
            Assert.AreEqual("Poli 2", arrested.Other);
        }

        [Test]
        public void DespuesDeEsposarElMensajeDejaDeDecirEsposando()
        {
            var game = new Game();
            ServerPlayer robber = game.Robber(1, new Vec3(10f, 0f, 0f));
            ServerPlayer cop = game.Cop(2, new Vec3(11.2f, 0f, 0f));
            game.Run(1.3f, id => id == 1 ? HoldX() : Idle());
            game.Run(3f, id => id == 2 ? HoldE() : Idle()); // sigue con E un segundo de más
            Assert.AreEqual(CustodyStatus.Detained, robber.Custody.Status);
            var view = new ArrestView();
            RoundTrip(cop, game, view);
            Assert.AreEqual(ArrestKind.None, view.Doing, "con E todavía apretada");
            game.Run(0.5f, _ => Idle());
            RoundTrip(cop, game, view);
            Assert.AreEqual(ArrestKind.None, view.Doing, "ya soltó");
        }

        private static void RoundTrip(ServerPlayer p, Game game, ArrestView view)
        {
            var writer = new NetDataWriter();
            ArrestCodec.Write(writer, p, game.World.Players);
            var reader = new NetDataReader(writer.CopyData());
            Assert.AreEqual((byte)MessageType.Arrest, reader.GetByte());
            ArrestCodec.Read(reader, view);
        }
    }
}
