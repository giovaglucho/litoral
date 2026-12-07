using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class RobberySystemTests
    {
        private const float Dt = 1f / 30f;

        private RobberyTuning tuning;
        private KioskLayout layout;
        private MovementTuning officerTuning;
        private TestWorld world;
        private RobberyState state;
        private CharacterState thief;

        [SetUp]
        public void SetUp()
        {
            tuning = new RobberyTuning
            {
                InteractDistance = 1.5f,
                CancelSpeed = 0.5f,
                PanelTamperSeconds = 3f,
                AlarmCountdownSeconds = 5f,
                EmployeeReactionSeconds = 2f,
                AimControlDistance = 7f,
                AimControlConeDegrees = 20f,
                RegisterOpenSeconds = 2f,
                RegisterCash = 1000,
                PoliceResponseSeconds = 4f,
                ArrestDistance = 1.4f,
                ArrestSeconds = 1f,
                EscapeDistance = 30f,
                LoseDistance = 15f,
            };
            // Local de 6 x 6 m con la puerta al sur (-Z).
            layout = new KioskLayout
            {
                Door = new Vec3(0f, 0f, -1f),
                InsideMin = new Vec3(-3f, 0f, 0f),
                InsideMax = new Vec3(3f, 3f, 6f),
                Panel = new Vec3(2f, 0f, -1f),
                Register = new Vec3(0f, 0f, 3f),
                Employee = new Vec3(0f, 0f, 5f),
                PoliceSpawn = new Vec3(0f, 0f, -20f),
            };
            officerTuning = new MovementTuning
            {
                WalkSpeed = 1.5f, JogSpeed = 4.6f, SprintSpeed = 7.5f, CrouchSpeed = 1.3f, AimWalkSpeed = 2f,
                GroundAcceleration = 22f, GroundDeceleration = 26f, AirAcceleration = 4f, TurnSpeed = 600f,
                JumpSpeed = 5.4f, Gravity = 18f, MaxFallSpeed = 40f, GroundStickSpeed = 2f,
                StandingHeight = 1.8f, CrouchingHeight = 1.2f,
            };
            world = new TestWorld();
            state = new RobberyState(tuning);
            thief = new CharacterState { Position = new Vec3(0f, 0f, -3f), Grounded = true };
        }

        private void Run(float seconds, bool interact = false)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                RobberySystem.Tick(state, thief, new RobberyInput { InteractHeld = interact }, tuning, layout,
                    officerTuning, world, Dt);
            }
        }

        private void AimAtEmployee()
        {
            thief.Aiming = true;
            thief.FacingYaw = 0f; // el empleado está al norte (+Z)
        }

        [Test]
        public void EntrarConLaAlarmaActivaArrancaLaCuentaYDespuesSuena()
        {
            thief.Position = new Vec3(0f, 0f, 1f);
            Run(Dt);
            Assert.AreEqual(AlarmState.Countdown, state.Alarm);
            Assert.Contains(RobberyEvent.AlarmCountdownStarted, state.Events);

            AimAtEmployee();
            Run(tuning.AlarmCountdownSeconds);
            Assert.AreEqual(AlarmState.Ringing, state.Alarm);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);
        }

        [Test]
        public void ManipularElPanelApagaLaAlarma()
        {
            thief.Position = layout.Panel;
            Run(tuning.PanelTamperSeconds + 0.1f, interact: true);
            Assert.AreEqual(AlarmState.Disabled, state.Alarm);

            thief.Position = new Vec3(0f, 0f, 1f);
            AimAtEmployee();
            Run(10f);
            Assert.AreEqual(AlarmState.Disabled, state.Alarm);
            Assert.AreEqual(PoliceState.None, state.Police);
        }

        [Test]
        public void SoltarLaTeclaCancelaYEmpiezaDeCero()
        {
            thief.Position = layout.Panel;
            Run(1f, interact: true);
            Assert.That(state.Panel.Progress, Is.GreaterThan(0.2f));
            Run(Dt, interact: false);
            Assert.Contains(RobberyEvent.ActionCancelled, state.Events);
            Assert.AreEqual(0f, state.Panel.Progress);
        }

        [Test]
        public void MoverseCancelaLaAccion()
        {
            thief.Position = layout.Panel;
            Run(1f, interact: true);
            thief.Velocity = new Vec3(3f, 0f, 0f);
            Run(Dt, interact: true);
            Assert.AreEqual(0f, state.Panel.Progress);
            Assert.AreEqual(AlarmState.Armed, state.Alarm);
        }

        [Test]
        public void ElEmpleadoApuntadoLevantaLasManosYNoAvisa()
        {
            thief.Position = new Vec3(0f, 0f, 1f);
            AimAtEmployee();
            Run(Dt);
            Assert.AreEqual(EmployeeState.HandsUp, state.Employee);
            Run(tuning.EmployeeReactionSeconds + 1f);
            Assert.AreEqual(EmployeeState.HandsUp, state.Employee);
        }

        [Test]
        public void SiNoSeLoControlaATiempoElEmpleadoAvisaALaPolicia()
        {
            // Con el panel apagado, igual avisa el empleado.
            state.Alarm = AlarmState.Disabled;
            thief.Position = new Vec3(0f, 0f, 1f);
            Run(tuning.EmployeeReactionSeconds + 0.1f);
            Assert.AreEqual(EmployeeState.Alerted, state.Employee);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);
        }

        [Test]
        public void ApuntarParaOtroLadoNoControlaAlEmpleado()
        {
            thief.Position = new Vec3(0f, 0f, 1f);
            thief.Aiming = true;
            thief.FacingYaw = 90f;
            Run(Dt);
            Assert.AreEqual(EmployeeState.Calm, state.Employee);
        }

        [Test]
        public void AbrirLaCajaSumaLaPlataALaMochila()
        {
            thief.Position = layout.Register;
            AimAtEmployee();
            Run(tuning.RegisterOpenSeconds + 0.1f, interact: true);
            Assert.AreEqual(tuning.RegisterCash, state.Loot);
            Assert.IsTrue(state.Register.Done);
            // No se abre dos veces.
            Run(tuning.RegisterOpenSeconds + 0.1f, interact: true);
            Assert.AreEqual(tuning.RegisterCash, state.Loot);
        }

        [Test]
        public void ElPolicíaLlegaYArrestaAlLadronQuieto()
        {
            thief.Position = layout.Register;
            Run(tuning.RegisterOpenSeconds + 0.1f, interact: true);
            Assert.AreEqual(PoliceState.Dispatched, state.Police);

            Run(tuning.PoliceResponseSeconds);
            Assert.AreEqual(PoliceState.OnScene, state.Police);
            Assert.IsNotNull(state.Officer);

            Run(10f);
            Assert.AreEqual(RobberyOutcome.Arrested, state.Outcome);
            Assert.AreEqual(0, state.Loot);
            Assert.AreEqual(tuning.RegisterCash, state.LootLost);
        }

        [Test]
        public void ConBotinLejosYSinPoliciaSeEscapa()
        {
            state.Alarm = AlarmState.Disabled;
            thief.Position = layout.Register;
            AimAtEmployee();
            Run(tuning.RegisterOpenSeconds + 0.1f, interact: true);
            thief.Position = new Vec3(0f, 0f, -1f - tuning.EscapeDistance - 1f);
            Run(Dt);
            Assert.AreEqual(RobberyOutcome.Escaped, state.Outcome);
            Assert.AreEqual(tuning.RegisterCash, state.Loot);
        }

        [Test]
        public void SinBotinNoHayEscape()
        {
            thief.Position = new Vec3(0f, 0f, -50f);
            Run(1f);
            Assert.AreEqual(RobberyOutcome.InProgress, state.Outcome);
        }

        [Test]
        public void ElPoliciaVaALaPuertaSiElLadronEstaAdentro()
        {
            var officer = new CharacterState { Position = new Vec3(10f, 0f, -1f) };
            thief.Position = new Vec3(2f, 0f, 4f);
            CharacterInput order = PoliceBrain.Think(officer, thief, layout);
            // Rumbo a la puerta (al oeste, -X), no directo al ladrón.
            Assert.AreEqual(-90f, order.LookYaw, 0.5f);
            Assert.IsTrue(order.Sprint);
        }
    }
}
