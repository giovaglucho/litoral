using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class HeistSystemTests
    {
        private const float Dt = 1f / 30f;

        private HeistTuning tuning;
        private ShopLayout layout;
        private HeistState state;
        private Backpack bag;
        private CharacterState thief;
        private bool robber;

        [SetUp]
        public void SetUp()
        {
            tuning = new HeistTuning
            {
                InteractDistance = 1.2f,
                CancelSpeed = 0.5f,
                AimControlDistance = 7f,
                AimControlConeDegrees = 20f,
                EmployeeReactionSeconds = 2f,
                KeyAskDistance = 2.5f,
                CustomerFleeSpeed = 4f,
                CustomerFreezeSeconds = 0.5f,
                AlarmCountdownSeconds = 5f,
                NeighborCallSeconds = 6f,
                EscapeDistance = 30f,
                ReopenSeconds = 3f,
                PanelTamperSeconds = 3f,
                PanelSmashSeconds = 1f,
                DoorForceSeconds = 1f,
                DoorPickSeconds = 4f,
                DoorOpenSeconds = 0.5f,
                RegisterSeconds = 2f,
                RegisterPickSeconds = 2f,
                CaseSmashSeconds = 0.5f,
                CabinetSeconds = 2f,
                SafeKeySeconds = 2f,
                AskKeySeconds = 1f,
            };
            // Local de 6 m de ancho: salón (z 0 a 6) con la puerta al sur y depósito (z 6.2 a 10) con
            // la puerta de servicio al este.
            layout = new ShopLayout
            {
                FrontDoorOutside = new Vec3(0f, 0f, -1f),
                FrontDoorInside = new Vec3(0f, 0f, 0.5f),
                ServiceDoorOutside = new Vec3(4f, 0f, 8f),
                ServiceDoorInside = new Vec3(2.5f, 0f, 8f),
                Panel = new Vec3(2f, 0f, -1f),
                FleePoint = new Vec3(0f, 0f, -10f),
                PoliceSpawn = new Vec3(0f, 0f, -40f),
            };
            layout.Rooms.Add(new ShopRoom("Salón", new Vec3(-3f, 0f, 0f), new Vec3(3f, 3f, 6f)));
            layout.Rooms.Add(new ShopRoom("Depósito", new Vec3(-3f, 0f, 6.2f), new Vec3(3f, 3f, 10f)));
            layout.Fixtures.Add(Fixture("caja", HeistSpotKind.Register, new Vec3(0f, 0f, 3f), 1000));
            layout.Fixtures.Add(Fixture("vitrina", HeistSpotKind.DisplayCase, new Vec3(-2f, 0f, 1.5f), 0, ("Reloj", 500)));
            layout.Fixtures.Add(Fixture("gabinete", HeistSpotKind.Cabinet, new Vec3(-2f, 0f, 7.5f), 200));
            layout.Fixtures.Add(Fixture("caja-fuerte", HeistSpotKind.Safe, new Vec3(0f, 0f, 9.5f), 5000));
            layout.Employees.Add(new EmployeeSpec { Position = new Vec3(0f, 0f, 5f), Room = 0 });
            layout.Employees.Add(new EmployeeSpec { Position = new Vec3(2f, 0f, 9.5f), Room = 1, HasKey = true });
            layout.Customers.Add(new CustomerSpec { Position = new Vec3(1.5f, 0f, 2f), Room = 0 });
            layout.Customers.Add(new CustomerSpec { Position = new Vec3(-1f, 0f, 1f), Room = 0, Flees = true });
            state = new HeistState(layout);
            bag = new Backpack(5, 3);
            thief = new CharacterState { Position = new Vec3(0f, 0f, -3f), Grounded = true };
            robber = true;
        }

        private static FixtureSpec Fixture(string id, HeistSpotKind kind, Vec3 position, int cash,
            params (string name, int value)[] items)
        {
            var fixture = new FixtureSpec { Id = id, Kind = kind, Position = position };
            fixture.Loot.Cash = cash;
            foreach ((string name, int value) in items) fixture.Loot.Items.Add(new LootItem(name, value));
            return fixture;
        }

        private bool Tick(int option = -1)
        {
            HeistSystem.Tick(state, thief, robber, new HeistInput { HeldOption = option }, bag, tuning, layout, Dt);
            return true;
        }

        /// <summary>Corre unos segundos y devuelve si en algún tick pasó el evento.</summary>
        private bool Run(float seconds, int option = -1, HeistEvent? watch = null)
        {
            bool seen = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                Tick(option);
                if (watch.HasValue && state.Events.Contains(watch.Value)) seen = true;
            }
            return seen;
        }

        /// <summary>Pasa a la mochila todo lo del mueble abierto (con los tiempos en 0: un par de ticks).</summary>
        private void TakeEverything()
        {
            Run(Dt);
            GridInventory contents = state.Fixtures[state.BrowsingFixture].Contents;
            foreach (GridItem item in new System.Collections.Generic.List<GridItem>(contents.Items))
                HeistSystem.RequestMove(state, contents, item, bag.Grid, 0, 0, false, true);
            Run(Dt);
        }

        private void StandAt(Vec3 point, float yaw = 0f)
        {
            thief.Position = point;
            thief.FacingYaw = yaw;
            thief.Velocity = Vec3.Zero;
        }

        /// <summary>Apunta al punto desde donde está.</summary>
        private void AimAt(Vec3 target)
        {
            Vec3 to = target - thief.Position;
            thief.FacingYaw = Angles.HeadingOf(to.X, to.Z);
            thief.Aiming = true;
        }

        [Test]
        public void Neighbor_SeesTheMenuButCannotRob()
        {
            robber = false;
            StandAt(layout.Fixtures[0].Position);
            Run(3f, option: 0);
            Assert.AreEqual(HeistSpotKind.Register, state.Menu.Kind);
            Assert.AreEqual(BlockReason.NotRobber, state.Menu.Options[0].Blocked);
            Assert.IsTrue(bag.IsEmpty);
            Assert.IsFalse(state.Started);
            Assert.AreEqual(CustomerState.Browsing, state.Customers[0].State);
        }

        [Test]
        public void RobberThroughTheFrontDoor_PeopleReactButTheAlarmDoesNotCount()
        {
            StandAt(new Vec3(0f, 0f, 1f));
            Tick();
            Assert.IsTrue(state.Started);
            Assert.AreEqual(CustomerState.Down, state.Customers[0].State);
            Assert.AreEqual(Stance.Crouching, state.Customers[0].Body.Stance);
            Assert.AreEqual(CustomerState.Fleeing, state.Customers[1].State);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
        }

        [Test]
        public void FleeingCustomer_CallsThePoliceWhenOutside()
        {
            StandAt(new Vec3(2f, 0f, 1f));
            AimAt(layout.Employees[0].Position);
            bool escaped = Run(4f, watch: HeistEvent.CustomerEscaped);
            Assert.IsTrue(escaped);
            Assert.AreEqual(CustomerState.Gone, state.Customers[1].State);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);
        }

        [Test]
        public void AimingAtAFleeingCustomer_MakesThemGetDown()
        {
            StandAt(new Vec3(0f, 0f, 2.5f));
            Tick();
            AimAt(state.Customers[1].Body.Position);
            Tick();
            Assert.AreEqual(CustomerState.Down, state.Customers[1].State);
            Assert.AreEqual(PoliceState.None, state.Police);
        }

        [Test]
        public void Employee_PressesPanicIfNotControlled_HandsUpIfAimedAt()
        {
            layout.Customers.Clear();
            state = new HeistState(layout);
            StandAt(new Vec3(-2f, 0f, 3f), 180f);
            bool alerted = Run(2.5f, watch: HeistEvent.EmployeeAlerted);
            Assert.IsTrue(alerted);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);

            SetUp();
            layout.Customers.Clear();
            state = new HeistState(layout);
            StandAt(new Vec3(-2f, 0f, 3f));
            AimAt(layout.Employees[0].Position);
            Run(3f);
            Assert.AreEqual(EmployeeState.HandsUp, state.Employees[0].State);
            Assert.AreEqual(PoliceState.None, state.Police);
        }

        [Test]
        public void Register_HoldToOpen_CancelsWhenMoving()
        {
            StandAt(layout.Fixtures[0].Position);
            Run(1f, option: 0);
            Assert.IsNotNull(state.Active);
            thief.Velocity = new Vec3(2f, 0f, 0f);
            bool cancelled = Run(Dt, option: 0, watch: HeistEvent.ActionCancelled);
            Assert.IsTrue(cancelled);
            Assert.IsNull(state.Active);

            thief.Velocity = Vec3.Zero;
            bool taken = Run(2.2f, option: 0, watch: HeistEvent.LootTaken);
            Assert.IsTrue(taken);
            Assert.AreEqual(0, bag.Cash, "la plata queda en la grilla del mueble, como efectivo");
            TakeEverything();
            Assert.AreEqual(1000, bag.Cash);
            Assert.IsTrue(state.Fixtures[0].Opened);
        }

        [Test]
        public void Panel_TamperDisablesTheAlarm_SmashMakesANeighborCall()
        {
            StandAt(layout.Panel);
            Run(3.2f, option: 0);
            Assert.AreEqual(AlarmState.Disabled, state.Alarm);
            Assert.IsFalse(state.NeighborCallPending);

            SetUp();
            StandAt(layout.Panel);
            Run(1.2f, option: 1);
            Assert.AreEqual(AlarmState.Disabled, state.Alarm);
            Assert.IsTrue(state.NeighborCallPending);
            bool called = Run(6.2f, watch: HeistEvent.NeighborCalled);
            Assert.IsTrue(called);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);
        }

        /// <summary>Pone ganzúas en la mochila (objeto de una casilla que se apila).</summary>
        private void GiveLockpicks(int count) =>
            bag.Grid.Add(new LootItem(LootItem.LockpickName, 50, 1, 1, ItemRarity.Common, 20), count);

        [Test]
        public void ServiceDoor_ForcingTripsTheAlarm_PickingIsSilentAndSpendsALockpick()
        {
            StandAt(layout.ServiceDoorOutside);
            Run(1.2f, option: 0);
            Assert.AreEqual(DoorState.Open, state.ServiceDoor);
            Assert.AreEqual(AlarmState.Countdown, state.Alarm);
            bool ringing = Run(5.2f, watch: HeistEvent.AlarmRinging);
            Assert.IsTrue(ringing);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);

            SetUp();
            GiveLockpicks(2);
            StandAt(layout.ServiceDoorOutside);
            bool used = Run(4.2f, option: 1, watch: HeistEvent.LockpickUsed);
            Assert.IsTrue(used);
            Assert.AreEqual(DoorState.Open, state.ServiceDoor);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
            Assert.AreEqual(1, bag.Grid.CountOf(LootItem.LockpickName), "se gasta una");
        }

        [Test]
        public void WithoutALockpick_OnlyBreaking()
        {
            StandAt(layout.ServiceDoorOutside);
            Run(0.2f);
            Assert.AreEqual(HeistAction.PickDoor, state.Menu.Options[1].Action);
            Assert.AreEqual(BlockReason.NeedsLockpick, state.Menu.Options[1].Blocked);
            Run(4.2f, option: 1);
            Assert.AreEqual(DoorState.Locked, state.ServiceDoor);

            StandAt(layout.Fixtures[0].Position);
            Run(0.2f);
            Assert.AreEqual(BlockReason.NeedsLockpick, state.Menu.Options[1].Blocked);
            GiveLockpicks(1);
            Run(0.2f);
            Assert.IsTrue(state.Menu.Options[1].Enabled);
        }

        [Test]
        public void Register_BreakingTripsTheAlarm_PickingIsSilentAndSpendsTheLastLockpick()
        {
            layout.Customers.Clear();
            state = new HeistState(layout);
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            Assert.IsTrue(state.Fixtures[0].Opened);
            Assert.AreEqual(AlarmState.Countdown, state.Alarm);

            SetUp();
            layout.Customers.Clear();
            state = new HeistState(layout);
            GiveLockpicks(1);
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Assert.AreEqual(2f, tuning.Duration(HeistAction.PickRegister), 1e-4f, "con ganzúa tarda lo mismo que romper");
            Run(2.2f, option: 1);
            Assert.IsTrue(state.Fixtures[0].Opened);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
            Assert.AreEqual(0, bag.Grid.CountOf(LootItem.LockpickName));
            Assert.IsTrue(bag.Grid.IsEmpty, "la casilla vacía desaparece");
        }

        [Test]
        public void DisplayCase_OnlySmashing_WhichTripsTheAlarm()
        {
            layout.Customers.Clear();
            state = new HeistState(layout);
            StandAt(layout.Fixtures[1].Position);
            AimAt(layout.Employees[0].Position);
            Run(0.7f, option: 0);
            Assert.AreEqual(AlarmState.Countdown, state.Alarm);
            Assert.IsTrue(state.Fixtures[1].Smashed);
            Assert.IsTrue(bag.Grid.IsEmpty, "los objetos quedan en la grilla del mueble");
            Assert.AreEqual(1, state.Fixtures[1].Contents.Count);
            Assert.AreEqual(1, state.BrowsingFixture, "la grilla del mueble se abre sola");

            SetUp();
            GiveLockpicks(3);
            StandAt(layout.Fixtures[1].Position);
            Run(0.2f);
            Assert.AreEqual(1, state.Menu.Options.Count, "la vitrina no tiene ganzúa, como en el género");
            Assert.AreEqual(HeistAction.SmashCase, state.Menu.Options[0].Action);
        }

        [Test]
        public void Safe_NeedsTheKey_WhichTheManagerGivesOnlyWithHandsUp()
        {
            Vec3 manager = layout.Employees[1].Position;
            StandAt(layout.Fixtures[3].Position);
            AimAt(manager);
            thief.Aiming = false;
            Tick(0);
            Assert.AreEqual(HeistSpotKind.Safe, state.Menu.Kind);
            Assert.AreEqual(BlockReason.NeedsKey, state.Menu.Options[0].Blocked);
            Assert.AreEqual(BlockReason.NeedsTool, state.Menu.Options[1].Blocked);

            StandAt(manager + new Vec3(-1.5f, 0f, -1.5f));
            Tick(0);
            Assert.AreEqual(HeistSpotKind.Employee, state.Menu.Kind);
            Assert.AreEqual(BlockReason.NotControlled, state.Menu.Options[0].Blocked);

            AimAt(manager);
            Tick();
            Assert.AreEqual(EmployeeState.HandsUp, state.Employees[1].State);
            bool key = Run(1.2f, option: 0, watch: HeistEvent.KeyObtained);
            Assert.IsTrue(key);
            Assert.IsTrue(state.HasKey);

            StandAt(layout.Fixtures[3].Position);
            AimAt(manager);
            Run(0.2f);
            Run(2.2f, option: 0);
            TakeEverything();
            Assert.AreEqual(5000, bag.Cash);
        }

        [Test]
        public void Police_ArrestTakesTheBag_ThenTheShopReopens()
        {
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            TakeEverything();
            Assert.AreEqual(1000, bag.Cash);
            // El cliente que huye avisa: el golpe queda denunciado.
            StandAt(new Vec3(0f, 0f, -5f));
            bool reported = Run(3f, watch: HeistEvent.PoliceDispatched);
            Assert.IsTrue(reported);
            HeistSystem.PoliceArrived(state);
            Assert.AreEqual(PoliceState.OnScene, state.Police);
            int lost = HeistSystem.RobberArrested(state, bag, tuning);
            Assert.AreEqual(1000, lost);
            Assert.AreEqual(HeistOutcome.Arrested, state.Outcome);
            Assert.AreEqual(1000, state.LostValue);
            Assert.IsTrue(bag.IsEmpty);
            bool reopened = Run(3.2f, watch: HeistEvent.ShopReopened);
            Assert.IsTrue(reopened);
            Assert.IsTrue(state.ReadyToReopen);
        }

        [Test]
        public void Escape_NotWhileAPoliceOfficerIsChasing()
        {
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            StandAt(new Vec3(0f, 0f, -35f));
            HeistSystem.Tick(state, thief, robber, new HeistInput { HeldOption = -1, PoliceOnTail = true }, bag, tuning, layout, Dt);
            Assert.AreEqual(HeistOutcome.InProgress, state.Outcome);
        }

        [Test]
        public void Escape_WalkingAwayBeforeThePoliceArrives()
        {
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            TakeEverything();
            StandAt(new Vec3(0f, 0f, -35f));
            bool escaped = Run(Dt, watch: HeistEvent.Escaped);
            Assert.IsTrue(escaped);
            Assert.AreEqual(HeistOutcome.Escaped, state.Outcome);
            Assert.AreEqual(1000, bag.Cash);
        }

        [Test]
        public void OpenedFixture_RevealsOneByOne_AndCashIsAnItemThatTakesACell()
        {
            tuning.RevealItemSeconds = 1.1f;
            tuning.TakeItemSeconds = 0.75f;
            layout.Fixtures[0].Loot.Items.Add(new LootItem("Cigarrillos", 300));
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            FixtureRuntime register = state.Fixtures[0];
            GridInventory contents = register.Contents;
            Assert.AreEqual(2, contents.Count, "la plata es un objeto más: efectivo");
            Assert.IsTrue(System.Linq.Enumerable.Any(contents.Items, i => i.Item.IsCash && i.Value == 1000));
            Assert.Greater(register.Hidden.Count, 0, "recién abierto, está tapado");

            // Lo tapado no se puede tomar.
            GridItem covered = register.Hidden[register.Hidden.Count - 1];
            Assert.IsFalse(HeistSystem.RequestMove(state, contents, covered, bag.Grid, 0, 0, false, true));

            bool revealed = Run(1.2f, watch: HeistEvent.ItemRevealed);
            Assert.IsTrue(revealed);
            Run(1.2f);
            Assert.AreEqual(0, register.Hidden.Count, "de a uno, 1,1 s cada cosa");

            GridItem cash = System.Linq.Enumerable.First(contents.Items, i => i.Item.IsCash);
            Assert.IsTrue(HeistSystem.RequestMove(state, contents, cash, bag.Grid, 0, 0, false, true));
            bool cashTaken = Run(0.8f, watch: HeistEvent.CashTaken);
            Assert.IsTrue(cashTaken);
            Assert.AreEqual(1000, bag.Cash, "el efectivo es la plata encima");
            Assert.AreEqual(1, bag.Grid.Count, "y ocupa una casilla de la mochila (hasta $ 25.000)");
            Assert.AreEqual(1, contents.Count);
        }

        [Test]
        public void TakingFromAFixture_OneByOne_WithTime()
        {
            tuning.TakeItemSeconds = 0.75f;
            layout.Customers.Clear();
            layout.Fixtures[1].Loot.Items.Add(new LootItem("Notebook", 900, 3, 2));
            layout.Fixtures[1].Loot.Items.Add(new LootItem("Celular", 300, 1, 1));
            state = new HeistState(layout);
            StandAt(layout.Fixtures[1].Position);
            AimAt(layout.Employees[0].Position);
            Run(0.7f, option: 0);
            GridInventory contents = state.Fixtures[1].Contents;
            var items = new System.Collections.Generic.List<GridItem>(contents.Items);
            foreach (GridItem item in items)
                Assert.IsTrue(HeistSystem.RequestMove(state, contents, item, bag.Grid, 0, 0, false, true));
            Assert.AreEqual(0, bag.Grid.Count, "nada pasa al instante");

            Run(0.8f);
            Assert.AreEqual(1, bag.Grid.Count, "el primero tarda 0,75 s");
            Assert.AreEqual(0f, HeistSystem.TakeProgress(state, contents.Items[contents.Count - 1], tuning), 1e-4f);
            Run(0.8f);
            Assert.AreEqual(items.Count >= 2 ? 2 : 1, bag.Grid.Count);

            // Devolverlo al mueble es al instante; alejarse corta la fila.
            GridItem back = bag.Grid.Items[0];
            Assert.IsTrue(HeistSystem.RequestMove(state, bag.Grid, back, contents, 0, 0, false, true));
            Assert.AreEqual(items.Count >= 2 ? 1 : 0, bag.Grid.Count);
            Assert.IsTrue(HeistSystem.RequestMove(state, contents, back, bag.Grid, 0, 0, false, true));
            StandAt(layout.Fixtures[1].Position + new Vec3(3f, 0f, 0f));
            Run(1f);
            Assert.AreEqual(0, state.Taking.Count);
        }

        [Test]
        public void OpenedFixture_ItemsGoToItsGrid_AndCanBeMovedToTheBackpack()
        {
            layout.Customers.Clear();
            layout.Fixtures[1].Loot.Items.Add(new LootItem("Notebook", 900, 3, 2));
            state = new HeistState(layout);
            StandAt(layout.Fixtures[1].Position);
            AimAt(layout.Employees[0].Position);
            Run(0.7f, option: 0);
            GridInventory contents = state.Fixtures[1].Contents;
            Assert.AreEqual(2, contents.Count);
            Assert.AreEqual(1, state.BrowsingFixture);

            GridItem notebook = contents.Items[0].Item.Name == "Notebook" ? contents.Items[0] : contents.Items[1];
            Assert.IsTrue(HeistSystem.MoveBetween(state, contents, notebook, bag.Grid, 0, 0, false));
            Assert.AreEqual(900, bag.Grid.TotalValue);
            Assert.AreEqual(1, contents.Count);

            // Cerrar y volver a revisar: el mueble abierto ofrece "Revisar" mientras le queden cosas.
            HeistSystem.CloseContainer(state);
            Run(0.2f);
            Assert.AreEqual(HeistAction.Browse, state.Menu.Options[0].Action);
            Run(Dt * 2, option: 0);
            Assert.AreEqual(1, state.BrowsingFixture);

            // Alejarse cierra la grilla.
            StandAt(layout.Fixtures[1].Position + new Vec3(3f, 0f, 0f));
            bool closed = Run(Dt, watch: HeistEvent.ContainerClosed);
            Assert.IsTrue(closed);
            Assert.AreEqual(-1, state.BrowsingFixture);
        }

        [Test]
        public void Fame_GivesExtraLoot()
        {
            layout.Customers.Clear();
            layout.BonusItems.Add(new LootItem("Cadenita", 700));
            state = new HeistState(layout);
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            var input = new HeistInput { HeldOption = 0, ExtraLootChance = 1f };
            bool bonus = false;
            for (float t = 0f; t < 2.2f; t += Dt)
            {
                HeistSystem.Tick(state, thief, robber, input, bag, tuning, layout, Dt);
                if (state.Events.Contains(HeistEvent.BonusLoot)) bonus = true;
            }
            Assert.IsTrue(bonus);
            Assert.IsTrue(System.Linq.Enumerable.Any(state.Fixtures[0].Contents.Items, i => i.Item.Name == "Cadenita"),
                "el extra queda en la grilla, junto al efectivo");
            Assert.AreEqual(0, state.BrowsingFixture, "se abre la grilla de la caja");

        }
    }
}
