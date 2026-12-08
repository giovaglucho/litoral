using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class PoliceSystemTests
    {
        private const float Dt = 1f / 30f;

        private PoliceTuning tuning;
        private MovementTuning movement;
        private TestSight sight;
        private PoliceWorld world;
        private PoliceForce force;
        private List<ICharacterCollision> bodies;
        private CharacterState robber;
        private bool isRobber;
        private int fame;
        private readonly List<PoliceEventKind> seen = new List<PoliceEventKind>();

        [SetUp]
        public void SetUp()
        {
            tuning = new PoliceTuning
            {
                PatrolsByFame = new[] { 1, 2, 2, 3, 3 },
                ViewDistance = 40f,
                ViewHalfAngle = 60f,
                NoticeDistance = 4f,
                NoticeSeconds = 0.6f,
                CrouchViewFactor = 0.5f,
                EyeHeight = 1.6f,
                LoseSightSeconds = 3f,
                SearchSeconds = 5f,
                ArrestDistance = 1.4f,
                ArrestSeconds = 1f,
                RadioDelaySeconds = 4f,
                BackupDistance = 120f,
                ArrivalDistance = 10f,
                SprintSpeed = 7f,
            };
            movement = new MovementTuning
            {
                WalkSpeed = 1.5f, JogSpeed = 4.6f, SprintSpeed = 7f, CrouchSpeed = 1.3f, AimWalkSpeed = 2f,
                GroundAcceleration = 22f, GroundDeceleration = 26f, AirAcceleration = 4f, TurnSpeed = 600f,
                JumpSpeed = 5.4f, Gravity = 18f, MaxFallSpeed = 40f, GroundStickSpeed = 2f,
                StandingHeight = 1.8f, CrouchingHeight = 1.2f,
            };
            // Barrio de 2 × 2 manzanas: calles en X y Z = 0, 50 y 100; manzanas edificadas entre medio.
            sight = new TestSight();
            sight.Blocks.Add((5f, 5f, 45f, 45f));
            sight.Blocks.Add((55f, 5f, 95f, 45f));
            sight.Blocks.Add((5f, 55f, 45f, 95f));
            sight.Blocks.Add((55f, 55f, 95f, 95f));
            world = new PoliceWorld(StreetGraph.Grid(new[] { 0f, 50f, 100f }, new[] { 0f, 50f, 100f }, 0f), sight);
            force = new PoliceForce(4, new Vec3(0f, 0f, 100f), seed: 7);
            bodies = new List<ICharacterCollision>();
            for (int i = 0; i < 4; i++) bodies.Add(new TestWorld());
            robber = new CharacterState { Position = new Vec3(100f, 0f, 100f), Grounded = true };
            isRobber = true;
            fame = 1;
            seen.Clear();
        }

        private void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                PoliceSystem.Tick(force, robber, isRobber, world, tuning, movement, bodies, fame, Dt);
                foreach (PoliceEvent e in force.Events) seen.Add(e.Kind);
            }
        }

        private int OnDuty()
        {
            int count = 0;
            foreach (PoliceOfficer officer in force.Officers) if (officer.OnDuty) count++;
            return count;
        }

        /// <summary>Pone al primer policía patrullando en una esquina, mirando hacia un lado.</summary>
        private PoliceOfficer PlacePatrol(Vec3 at, float yaw, int nextNode)
        {
            PoliceSystem.Populate(force, world, tuning, fame);
            PoliceOfficer officer = force.Officers[0];
            officer.Body.Position = at;
            officer.Body.FacingYaw = yaw;
            officer.PreviousNode = -1;
            officer.NextNode = nextNode;
            return officer;
        }

        [Test]
        public void MoreFame_MorePatrolsOnTheStreet()
        {
            PoliceSystem.Populate(force, world, tuning, fame);
            Assert.AreEqual(1, OnDuty());
            fame = 5;
            Run(1f);
            Assert.AreEqual(3, OnDuty(), "salen de la comisaría hasta completar las patrullas del nivel");
        }

        [Test]
        public void Patrol_WalksTheStreets_WithoutCrossingBlocks()
        {
            isRobber = false;
            PoliceOfficer officer = PlacePatrol(new Vec3(0f, 0f, 0f), 0f, 0);
            Vec3 start = officer.Body.Position;
            for (int i = 0; i < 40 * 30; i++)
            {
                PoliceSystem.Tick(force, robber, isRobber, world, tuning, movement, bodies, fame, Dt);
                Assert.IsFalse(sight.Inside(officer.Body.Position), "camina por la calle, no por adentro de una manzana");
            }
            Assert.Greater((officer.Body.Position - start).HorizontalLength + 1f, 20f);
            Assert.AreEqual(OfficerMode.Patrol, officer.Mode);
        }

        [Test]
        public void Patrol_SeesARobberAhead_ChasesAndArrests()
        {
            // Patrulla en la esquina (0, 0) mirando al norte; el ladrón, 25 m más adelante por la misma calle.
            PlacePatrol(new Vec3(0f, 0f, 0f), 0f, 3);
            robber.Position = new Vec3(0f, 0f, 25f);
            Run(12f);
            Assert.Contains(PoliceEventKind.Spotted, seen);
            Assert.Contains(PoliceEventKind.Arrested, seen);
        }

        [Test]
        public void SurrenderedRobber_IsNoticedAtOnce_AndCuffed()
        {
            PlacePatrol(new Vec3(0f, 0f, 0f), 0f, 3);
            robber.Position = new Vec3(0f, 0f, 25f);
            Run(0.2f);
            Assert.IsFalse(seen.Contains(PoliceEventKind.Spotted), "una patrulla tranquila tarda en darse cuenta");

            SetUp();
            PlacePatrol(new Vec3(0f, 0f, 0f), 0f, 3);
            robber.Position = new Vec3(0f, 0f, 25f);
            force.RobberHelpless = true;
            Run(0.2f);
            Assert.Contains(PoliceEventKind.Spotted, seen);
            Run(8f);
            Assert.Contains(PoliceEventKind.Arrested, seen);
        }

        [Test]
        public void RobberBehindABlock_OrANeighbor_IsNotChased()
        {
            PoliceOfficer officer = PlacePatrol(new Vec3(0f, 0f, 0f), 45f, 0);
            officer.NextNode = -1;
            robber.Position = new Vec3(50f, 0f, 30f); // del otro lado de la manzana
            Run(1.5f);
            Assert.IsFalse(seen.Contains(PoliceEventKind.Spotted));

            robber.Position = new Vec3(0f, 0f, 15f);
            officer.Body.FacingYaw = 0f;
            isRobber = false; // a cara descubierta, es un vecino
            Run(1.5f);
            Assert.IsFalse(seen.Contains(PoliceEventKind.Spotted));
        }

        [Test]
        public void Report_TheNearestPatrolAndABackupGo_AndArrive()
        {
            isRobber = true;
            robber.Position = new Vec3(-40f, 0f, -40f); // lejos y fuera de la vista
            PlacePatrol(new Vec3(100f, 0f, 0f), 0f, 2);
            PoliceSystem.Report(force, new Vec3(100f, 0f, 50f), world, tuning, delayFactor: 0.5f);
            Assert.AreEqual(2f, force.IncidentDelay, 0.01f, "con más fama el aviso llega antes");
            Assert.Greater(force.Eta, 2f);
            Run(1.9f);
            Assert.IsFalse(seen.Contains(PoliceEventKind.Responding));
            Run(0.2f);
            Assert.Contains(PoliceEventKind.Responding, seen);
            Assert.AreEqual(OfficerMode.Respond, force.Officers[0].Mode);
            Assert.AreEqual(2, OnDuty(), "sale un refuerzo de la comisaría");
            Run(15f);
            Assert.Contains(PoliceEventKind.Arrived, seen);
        }

        [Test]
        public void LosingSight_TheySearch_ThenGiveUp()
        {
            PlacePatrol(new Vec3(0f, 0f, 0f), 0f, 3);
            robber.Position = new Vec3(0f, 0f, 30f);
            Run(1f);
            Assert.Contains(PoliceEventKind.Spotted, seen);
            // Se mete detrás de una manzana, lejos.
            robber.Position = new Vec3(100f, 0f, 100f);
            robber.Stance = Stance.Crouching;
            Run(tuning.LoseSightSeconds + 1f);
            Assert.Contains(PoliceEventKind.LostSight, seen);
            Run(tuning.SearchSeconds + 6f);
            Assert.Contains(PoliceEventKind.GaveUp, seen);
            Assert.IsFalse(force.Hunting);
        }

        [Test]
        public void Report_WithBlockade_AnOfficerGoesToCutThePass_ThenLeaves()
        {
            tuning.BlockadeSeconds = 45f;
            isRobber = false; // un vecino: nadie lo persigue, se ve solo el cerco
            Run(0.5f);
            var pass = new Vec3(100f, 0f, 0f);
            PoliceSystem.Report(force, new Vec3(50f, 0f, 50f), world, tuning, 1f, pass);
            Run(0.2f);
            Assert.IsTrue(force.BlockadeActive);
            Assert.Contains(PoliceEventKind.Blocking, seen);
            PoliceOfficer blocker = System.Array.Find(force.Officers, o => o.Mode == OfficerMode.Block);
            Assert.IsNotNull(blocker);
            Run(34f);
            Assert.Less((blocker.Body.Position - pass).HorizontalLength, 2.5f, "llegó al Paso");
            Run(12f);
            Assert.IsFalse(force.BlockadeActive);
            Assert.Contains(PoliceEventKind.BlockadeOver, seen);
            Assert.AreNotEqual(OfficerMode.Block, blocker.Mode);
        }

        [Test]
        public void Blockade_SeesTheRobberComing_AndChasesAtOnce()
        {
            tuning.BlockadeSeconds = 60f;
            Run(0.2f);
            var pass = new Vec3(100f, 0f, 0f);
            robber.Position = new Vec3(100f, 0f, 100f);
            isRobber = false;
            PoliceSystem.Report(force, new Vec3(50f, 0f, 50f), world, tuning, 1f, pass);
            Run(36f);
            PoliceOfficer blocker = System.Array.Find(force.Officers, o => o.Blockade);
            Assert.AreEqual(OfficerMode.Block, blocker.Mode);
            // El ladrón baja por la calle de X = 100 hacia el Paso: lo ve y lo persigue.
            isRobber = true;
            robber.Position = new Vec3(100f, 0f, 25f);
            Run(0.3f);
            Assert.AreEqual(OfficerMode.Chase, blocker.Mode);
        }

        [Test]
        public void Streets_ShortestPathFollowsTheGrid()
        {
            List<int> path = world.Streets.Path(0, 8);
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(200f, world.Streets.Length(path), 0.01f);
        }
    }
}
