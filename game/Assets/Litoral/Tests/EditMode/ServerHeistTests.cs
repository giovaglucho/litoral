using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;
using Litoral.Simulation.Roles;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F2 parte C: el golpe chico corre en el servidor; la plata y los objetos se mueven ahí.</summary>
    public sealed class ServerHeistTests
    {
        private const float Dt = 1f / 30f;
        private static readonly RoleTuning Roles = new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.5f };

        private ShopLayout layout;
        private HeistTuning tuning;
        private ServerHeist heist;
        private ServerPlayer robber;
        private ServerPlayer neighbor;
        private List<ServerPlayer> players;

        [SetUp]
        public void SetUp()
        {
            tuning = new HeistTuning
            {
                InteractDistance = 1.2f, CancelSpeed = 0.5f, AimControlDistance = 7f, AimControlConeDegrees = 20f,
                EmployeeReactionSeconds = 2f, KeyAskDistance = 2.5f, CustomerFleeSpeed = 4f, CustomerFreezeSeconds = 0.5f,
                AlarmCountdownSeconds = 5f, NeighborCallSeconds = 6f, EscapeDistance = 30f, ReopenSeconds = 3f,
                PanelTamperSeconds = 3f, PanelSmashSeconds = 1f, DoorForceSeconds = 1f, DoorPickSeconds = 4f,
                DoorOpenSeconds = 0.5f, RegisterSeconds = 2f, RegisterPickSeconds = 2f, CaseSmashSeconds = 0.5f,
                CabinetSeconds = 2f, SafeKeySeconds = 2f, AskKeySeconds = 1f,
            };
            layout = new ShopLayout
            {
                FrontDoorOutside = new Vec3(0f, 0f, -1f),
                FrontDoorInside = new Vec3(0f, 0f, 0.5f),
                ServiceDoorOutside = new Vec3(4f, 0f, 8f),
                ServiceDoorInside = new Vec3(2.5f, 0f, 8f),
                Panel = new Vec3(2f, 0f, -1f),
                FleePoint = new Vec3(0f, 0f, -10f),
            };
            layout.Rooms.Add(new ShopRoom("Salón", new Vec3(-3f, 0f, 0f), new Vec3(3f, 3f, 6f)));
            var register = new FixtureSpec { Id = "caja", Kind = HeistSpotKind.Register, Position = new Vec3(0f, 0f, 3f), GridWidth = 4, GridHeight = 3 };
            register.Loot.Cash = 1000;
            layout.Fixtures.Add(register);
            layout.Employees.Add(new EmployeeSpec { Position = new Vec3(0f, 0f, 5f), Room = 0 });
            heist = new ServerHeist(layout, tuning, 1);
            robber = Player(1, new Vec3(0f, 0f, 2.6f), robber: true);
            neighbor = Player(2, new Vec3(1f, 0f, -3f), robber: false);
            players = new List<ServerPlayer> { robber, neighbor };
        }

        private static ServerPlayer Player(byte id, Vec3 at, bool robber) => new ServerPlayer
        {
            Id = id,
            Name = "J" + id,
            State = new CharacterState { Position = at, Grounded = true },
            Role = new PlayerRole(Roles, inCity: true, maskOn: robber),
            Bag = new Backpack(5, 3),
        };

        private void Run(float seconds, sbyte option)
        {
            robber.HeldOption = option;
            for (float t = 0f; t < seconds; t += Dt) heist.Tick(players, Dt);
            robber.HeldOption = -1;
        }

        private void AimAtCashier()
        {
            Vec3 to = layout.Employees[0].Position - robber.State.Position;
            robber.State.FacingYaw = Angles.HeadingOf(to.X, to.Z);
            robber.State.Aiming = true;
        }

        private void OpenRegister()
        {
            AimAtCashier();
            Run(2.3f, 0);
            Assert.IsTrue(heist.State.Fixtures[0].Opened, "la caja se abrió en el servidor");
            Assert.AreEqual(0, heist.State.BrowsingFixture);
        }

        private HeistRequest TakeCash()
        {
            GridItem cash = heist.State.Fixtures[0].Contents.Items[0];
            return new HeistRequest
            {
                Kind = HeistRequestKind.QuickMove, From = HeistGrid.Container, ItemX = (byte)cash.X, ItemY = (byte)cash.Y,
                To = HeistGrid.Bag,
            };
        }

        [Test]
        public void ElLadronMasCercaEsElQueRoba()
        {
            heist.Tick(players, Dt);
            Assert.AreSame(robber, heist.Actor);
        }

        [Test]
        public void SiNadieEmpezoElLocalPasaAlLadronQueQuedaClaramenteMasCerca()
        {
            ServerPlayer other = Player(3, new Vec3(0f, 0f, -12f), robber: true);
            players.Add(other);
            robber.State.Position = new Vec3(0f, 0f, -10f);
            heist.Tick(players, Dt);
            Assert.AreSame(robber, heist.Actor);
            other.State.Position = new Vec3(0f, 0f, -9.5f);
            heist.Tick(players, Dt);
            Assert.AreSame(robber, heist.Actor, "medio metro no alcanza: no salta de uno a otro");
            other.State.Position = new Vec3(0f, 0f, -2f);
            heist.Tick(players, Dt);
            Assert.AreSame(other, heist.Actor, "el otro quedó mucho más cerca de la puerta");
        }

        [Test]
        public void LaPlataPasaALaMochilaDelLadronEnElServidor()
        {
            OpenRegister();
            Assert.IsTrue(heist.Request(robber, TakeCash()));
            Run(0.2f, -1);
            Assert.AreEqual(1000, robber.Bag.Cash);
            Assert.AreEqual(0, neighbor.Bag.Cash);
        }

        [Test]
        public void ElQueNoRobaNoPuedeSacarNadaDelMueble()
        {
            OpenRegister();
            Assert.IsFalse(heist.Request(neighbor, TakeCash()));
            Run(0.2f, -1);
            Assert.AreEqual(0, neighbor.Bag.Cash);
            Assert.AreEqual(0, robber.Bag.Cash);
        }

        [Test]
        public void UnVecinoNoPuedeRobarAunqueSuVentanaLoPida()
        {
            // F3 parte A: el rol vale en el servidor. Un vecino solo frente a la caja, manteniendo la opción, no abre nada.
            players = new List<ServerPlayer> { neighbor };
            neighbor.State.Position = robber.State.Position;
            neighbor.HeldOption = 0;
            for (float t = 0f; t < 3f; t += Dt) heist.Tick(players, Dt);
            Assert.AreSame(neighbor, heist.Actor);
            Assert.IsFalse(heist.State.Fixtures[0].Opened, "la caja sigue cerrada");
            Assert.IsFalse(heist.State.Started, "no empezó ningún golpe");
            Assert.AreEqual(0, neighbor.Bag.Cash);
        }

        [Test]
        public void UnPedidoDeUnObjetoQueNoEstaSeRechaza()
        {
            OpenRegister();
            var made = new HeistRequest { Kind = HeistRequestKind.QuickMove, From = HeistGrid.Container, ItemX = 3, ItemY = 2, To = HeistGrid.Bag };
            Assert.IsFalse(heist.Request(robber, made));
        }

        [Test]
        public void SiElLadronSeVaDejaDeRobarYSeCierraElMueble()
        {
            OpenRegister();
            players.Remove(robber);
            heist.Remove(robber);
            heist.Tick(players, Dt);
            Assert.AreNotSame(robber, heist.Actor);
            Assert.AreEqual(-1, heist.State.BrowsingFixture);
        }

        [Test]
        public void ElGolpeLlegaAlClienteComoEstaEnElServidor()
        {
            OpenRegister();
            heist.Request(robber, TakeCash());
            Run(0.2f, -1);
            var writer = new NetDataWriter();
            HeistCodec.WriteShared(writer, heist.State);
            HeistCodec.WriteGrid(writer, robber.Bag.Grid);
            HeistCodec.WritePrivate(writer, heist.State);
            HeistCodec.WriteEvents(writer, new List<HeistEvent> { HeistEvent.CashTaken });

            var client = new HeistState(layout);
            var reader = new NetDataReader(writer.CopyData());
            HeistCodec.ReadShared(reader, client);
            GridInventory bag = HeistCodec.ReadGrid(reader);
            HeistCodec.ReadPrivate(reader, client, bag);
            var events = new List<HeistEvent>();
            HeistCodec.ReadEvents(reader, events);

            Assert.IsTrue(client.Started);
            Assert.IsTrue(client.Fixtures[0].Opened);
            Assert.AreEqual(EmployeeState.HandsUp, client.Employees[0].State);
            Assert.AreEqual(heist.State.BrowsingFixture, client.BrowsingFixture);
            Assert.AreEqual(1000, bag.CountOf(LootItem.CashName));
            Assert.AreEqual(heist.State.LastCash, client.LastCash);
            Assert.AreEqual(heist.State.Menu.Options.Count, client.Menu.Options.Count);
            CollectionAssert.AreEqual(new[] { HeistEvent.CashTaken }, events);
            Assert.AreEqual(0, reader.AvailableBytes, "se leyó todo");
        }

        [Test]
        public void LoTapadoViajaSinNombreNiValor()
        {
            var grid = new GridInventory(4, 3);
            GridItem watch = grid.TryPlace(new LootItem("Reloj de oro", 9000, 1, 1, ItemRarity.Legendary), 1, 0, false);
            grid.TryPlace(new LootItem("Encendedor", 300), 0, 0, false);
            var writer = new NetDataWriter();
            HeistCodec.WriteGrid(writer, grid, new List<GridItem> { watch });
            GridInventory read = HeistCodec.ReadGrid(new NetDataReader(writer.CopyData()));
            Assert.AreEqual(HeistCodec.HiddenName, read.ItemAt(1, 0).Item.Name);
            Assert.AreEqual(0, read.ItemAt(1, 0).Item.Value);
            Assert.AreEqual("Encendedor", read.ItemAt(0, 0).Item.Name);
        }

        [Test]
        public void ElPedidoIdaYVuelta()
        {
            var request = new HeistRequest
            {
                Kind = HeistRequestKind.Move, From = HeistGrid.Container, ItemX = 2, ItemY = 1, To = HeistGrid.Bag, X = 3, Y = 0, Rotated = true,
            };
            var writer = new NetDataWriter();
            request.Write(writer);
            Assert.AreEqual(HeistRequest.Size, writer.Length);
            Assert.IsTrue(HeistRequest.TryRead(new NetDataReader(writer.CopyData()), out HeistRequest read));
            Assert.AreEqual(request.Kind, read.Kind);
            Assert.AreEqual(request.ItemX, read.ItemX);
            Assert.AreEqual(request.X, read.X);
            Assert.IsTrue(read.Rotated);
        }

        [Test]
        public void AcomodarLaPropiaMochilaLoPuedeCualquiera()
        {
            neighbor.Bag.Grid.TryPlace(new LootItem("Encendedor", 300), 0, 0, false);
            var move = new HeistRequest { Kind = HeistRequestKind.Move, From = HeistGrid.Bag, ItemX = 0, ItemY = 0, To = HeistGrid.Bag, X = 4, Y = 2 };
            Assert.IsTrue(heist.Request(neighbor, move));
            Assert.IsNotNull(neighbor.Bag.Grid.ItemAt(4, 2));
        }
    }
}
