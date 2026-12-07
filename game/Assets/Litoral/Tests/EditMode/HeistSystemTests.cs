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
        private MovementTuning officerTuning;
        private TestWorld world;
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
                PoliceResponseSeconds = 4f,
                ArrestDistance = 1.4f,
                ArrestSeconds = 1f,
                EscapeDistance = 30f,
                LoseDistance = 15f,
                ReopenSeconds = 3f,
                PanelTamperSeconds = 3f,
                PanelSmashSeconds = 1f,
                DoorForceSeconds = 1f,
                DoorPickSeconds = 4f,
                DoorOpenSeconds = 0.5f,
                RegisterSeconds = 2f,
                CaseSmashSeconds = 0.5f,
                CasePickSeconds = 3f,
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
            officerTuning = new MovementTuning
            {
                WalkSpeed = 1.5f, JogSpeed = 4.6f, SprintSpeed = 7.5f, CrouchSpeed = 1.3f, AimWalkSpeed = 2f,
                GroundAcceleration = 22f, GroundDeceleration = 26f, AirAcceleration = 4f, TurnSpeed = 600f,
                JumpSpeed = 5.4f, Gravity = 18f, MaxFallSpeed = 40f, GroundStickSpeed = 2f,
                StandingHeight = 1.8f, CrouchingHeight = 1.2f,
            };
            world = new TestWorld();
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
            HeistSystem.Tick(state, thief, robber, new HeistInput { HeldOption = option }, bag, tuning, layout,
                officerTuning, world, Dt);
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

        [Test]
        public void ServiceDoor_ForcingTripsTheAlarm_PickingIsSilent()
        {
            StandAt(layout.ServiceDoorOutside);
            Run(1.2f, option: 0);
            Assert.AreEqual(DoorState.Open, state.ServiceDoor);
            Assert.AreEqual(AlarmState.Countdown, state.Alarm);
            bool ringing = Run(5.2f, watch: HeistEvent.AlarmRinging);
            Assert.IsTrue(ringing);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);

            SetUp();
            StandAt(layout.ServiceDoorOutside);
            Run(4.2f, option: 1);
            Assert.AreEqual(DoorState.Open, state.ServiceDoor);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
        }

        [Test]
        public void DisplayCase_SmashingTripsTheAlarm_PickingDoesNot()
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
            layout.Customers.Clear();
            state = new HeistState(layout);
            StandAt(layout.Fixtures[1].Position);
            AimAt(layout.Employees[0].Position);
            Run(3.2f, option: 1);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
            Assert.IsFalse(state.Fixtures[1].Smashed);
            Assert.AreEqual(500, state.Fixtures[1].Contents.TotalValue);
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
            Assert.AreEqual(5000, bag.Cash);
        }

        [Test]
        public void Police_ArrestTakesTheBag_ThenTheShopReopens()
        {
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            Assert.AreEqual(1000, bag.Cash);
            // El cliente que huye avisa; el ladrón espera afuera a que llegue el policía.
            StandAt(new Vec3(0f, 0f, -5f));
            bool arrested = Run(12f, watch: HeistEvent.Arrested);
            Assert.IsTrue(arrested);
            Assert.AreEqual(HeistOutcome.Arrested, state.Outcome);
            Assert.AreEqual(1000, state.LostValue);
            Assert.IsTrue(bag.IsEmpty);
            bool reopened = Run(3.2f, watch: HeistEvent.ShopReopened);
            Assert.IsTrue(reopened);
            Assert.IsTrue(state.ReadyToReopen);
        }

        [Test]
        public void Escape_WalkingAwayBeforeThePoliceArrives()
        {
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            Run(2.2f, option: 0);
            StandAt(new Vec3(0f, 0f, -35f));
            bool escaped = Run(Dt, watch: HeistEvent.Escaped);
            Assert.IsTrue(escaped);
            Assert.AreEqual(HeistOutcome.Escaped, state.Outcome);
            Assert.AreEqual(1000, bag.Cash);
        }

        [Test]
        public void OpenedFixture_ItemsGoToItsGrid_AndCanBeMovedToTheBackpack()
        {
            layout.Customers.Clear();
            layout.Fixtures[1].Loot.Items.Add(new LootItem("Notebook", 900, 3, 2));
            state = new HeistState(layout);
            StandAt(layout.Fixtures[1].Position);
            AimAt(layout.Employees[0].Position);
            Run(3.2f, option: 1);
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
        public void Fame_GivesExtraLoot_AndBringsThePoliceSooner()
        {
            layout.Customers.Clear();
            layout.BonusItems.Add(new LootItem("Cadenita", 700));
            state = new HeistState(layout);
            StandAt(layout.Fixtures[0].Position);
            AimAt(layout.Employees[0].Position);
            var input = new HeistInput { HeldOption = 0, ExtraLootChance = 1f, PoliceResponseFactor = 0.5f };
            bool bonus = false;
            for (float t = 0f; t < 2.2f; t += Dt)
            {
                HeistSystem.Tick(state, thief, robber, input, bag, tuning, layout, officerTuning, world, Dt);
                if (state.Events.Contains(HeistEvent.BonusLoot)) bonus = true;
            }
            Assert.IsTrue(bonus);
            Assert.AreEqual("Cadenita", state.Fixtures[0].Contents.Items[0].Item.Name);
            Assert.AreEqual(0, state.BrowsingFixture, "la caja no tenía objetos: ahora sí, y se abre su grilla");

            // Con la mitad de tiempo de respuesta: el empleado sin controlar aprieta el pánico y la policía tarda la mitad.
            state = new HeistState(layout);
            StandAt(new Vec3(-2f, 0f, 3f), 180f);
            thief.Aiming = false;
            var calm = new HeistInput { HeldOption = -1, PoliceResponseFactor = 0.5f };
            for (float t = 0f; t < 2.5f && state.Police == PoliceState.None; t += Dt)
            {
                HeistSystem.Tick(state, thief, robber, calm, bag, tuning, layout, officerTuning, world, Dt);
            }
            Assert.AreEqual(PoliceState.Dispatched, state.Police);
            Assert.AreEqual(tuning.PoliceResponseSeconds * 0.5f, state.PoliceEta, 0.1f);
        }
    }
}
