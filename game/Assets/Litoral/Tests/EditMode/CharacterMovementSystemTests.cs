using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class CharacterMovementSystemTests
    {
        private const float Dt = 1f / 30f;

        private MovementTuning tuning;
        private TestWorld world;
        private CharacterState state;

        [SetUp]
        public void SetUp()
        {
            // Valores de prueba (no son los del juego): solo importa su orden y proporción.
            tuning = new MovementTuning
            {
                WalkSpeed = 1.5f,
                JogSpeed = 3.5f,
                SprintSpeed = 6f,
                CrouchSpeed = 1.2f,
                AimWalkSpeed = 2f,
                GroundAcceleration = 20f,
                GroundDeceleration = 25f,
                AirAcceleration = 3f,
                TurnSpeed = 540f,
                JumpSpeed = 5f,
                Gravity = 18f,
                MaxFallSpeed = 30f,
                GroundStickSpeed = 2f,
                StandingHeight = 1.8f,
                CrouchingHeight = 1.1f,
            };
            world = new TestWorld();
            state = new CharacterState { Grounded = true };
        }

        private void Run(CharacterInput input, float seconds)
        {
            int ticks = (int)System.Math.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++) Step(input);
        }

        private void Step(CharacterInput input) =>
            CharacterMovementSystem.Tick(state, input, tuning, world, Dt);

        private static CharacterInput Forward(float yaw = 0f) => new CharacterInput { MoveForward = 1f, LookYaw = yaw };

        [Test]
        public void StandsStillWithoutInput()
        {
            Run(new CharacterInput(), 1f);

            Assert.AreEqual(0f, state.Position.HorizontalLength, 1e-5f);
            Assert.AreEqual(Gait.Still, state.Gait);
            Assert.IsTrue(state.Grounded);
        }

        [Test]
        public void DefaultPaceIsJogAndNeverFaster()
        {
            Run(Forward(), 2f);

            Assert.AreEqual(Gait.Jog, state.Gait);
            Assert.AreEqual(tuning.JogSpeed, state.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void SprintAndWalkChangeTheSpeed()
        {
            var sprint = Forward();
            sprint.Sprint = true;
            Run(sprint, 2f);
            Assert.AreEqual(tuning.SprintSpeed, state.HorizontalSpeed, 1e-3f);

            var walk = Forward();
            walk.Walk = true;
            Run(walk, 2f);
            Assert.AreEqual(tuning.WalkSpeed, state.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void SpeedBuildsUpGradually()
        {
            Step(Forward());

            Assert.Greater(state.HorizontalSpeed, 0f);
            Assert.Less(state.HorizontalSpeed, tuning.JogSpeed);
        }

        [Test]
        public void DiagonalIsNotFaster()
        {
            Run(new CharacterInput { MoveForward = 1f, MoveRight = 1f }, 2f);

            Assert.AreEqual(tuning.JogSpeed, state.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void MovementIsRelativeToTheCamera()
        {
            // Cámara mirando a +X: "adelante" es +X y "derecha" es -Z.
            Run(Forward(yaw: 90f), 1f);
            Assert.Greater(state.Position.X, 1f);
            Assert.AreEqual(0f, state.Position.Z, 1e-3f);

            state = new CharacterState { Grounded = true };
            Run(new CharacterInput { MoveRight = 1f, LookYaw = 90f }, 1f);
            Assert.Less(state.Position.Z, -1f);
        }

        [Test]
        public void BodyTurnsTowardsTheMovementGradually()
        {
            // Pedir ir hacia atrás: el cuerpo gira, pero no de golpe.
            Step(new CharacterInput { MoveForward = -1f });
            float firstTick = System.Math.Abs(state.FacingYaw);
            Assert.Greater(firstTick, 0f);
            Assert.Less(firstTick, 180f);

            Run(new CharacterInput { MoveForward = -1f }, 1f);
            Assert.AreEqual(180f, System.Math.Abs(state.FacingYaw), 1e-3f);
        }

        [Test]
        public void AimingFacesTheCameraAndStrafesSlowly()
        {
            var aim = new CharacterInput { MoveRight = 1f, LookYaw = 30f, Aim = true, Sprint = true };
            Run(aim, 2f);

            Assert.AreEqual(Gait.AimWalk, state.Gait);
            Assert.AreEqual(30f, state.FacingYaw, 1e-3f);
            Assert.AreEqual(tuning.AimWalkSpeed, state.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void CrouchTogglesAndIsSlow()
        {
            Step(new CharacterInput { CrouchPressed = true });
            Assert.AreEqual(Stance.Crouching, state.Stance);

            Run(Forward(), 2f);
            Assert.AreEqual(Gait.Crouch, state.Gait);
            Assert.AreEqual(tuning.CrouchSpeed, state.HorizontalSpeed, 1e-3f);

            Step(new CharacterInput { CrouchPressed = true });
            Assert.AreEqual(Stance.Standing, state.Stance);
        }

        [Test]
        public void CannotStandUpUnderALowCeiling()
        {
            world.CeilingHeight = 1.4f;
            world.CeilingStartX = 0f;
            state.Position = new Vec3(1f, 0f, 0f);
            Step(new CharacterInput { CrouchPressed = true });

            Step(new CharacterInput { CrouchPressed = true });
            Step(new CharacterInput { JumpPressed = true });

            Assert.AreEqual(Stance.Crouching, state.Stance);
            Assert.AreEqual(0f, state.Position.Y, 1e-5f);
        }

        [Test]
        public void SprintingWhileCrouchedStandsUp()
        {
            Step(new CharacterInput { CrouchPressed = true });
            var sprint = Forward();
            sprint.Sprint = true;
            Step(sprint);

            Assert.AreEqual(Stance.Standing, state.Stance);
        }

        [Test]
        public void JumpGoesUpAndLandsWithEvents()
        {
            Step(new CharacterInput { JumpPressed = true });
            Assert.IsTrue(state.JustJumped);
            Assert.IsFalse(state.Grounded);
            Assert.Greater(state.Position.Y, 0f);

            Step(new CharacterInput());
            Assert.IsFalse(state.JustJumped, "El evento dura un solo tick.");

            float peak = 0f;
            int landings = 0;
            for (int i = 0; i < 60; i++)
            {
                Step(new CharacterInput());
                if (state.Position.Y > peak) peak = state.Position.Y;
                if (state.JustLanded) landings++;
            }

            float expectedPeak = tuning.JumpSpeed * tuning.JumpSpeed / (2f * tuning.Gravity);
            Assert.AreEqual(expectedPeak, peak, 0.1f);
            Assert.AreEqual(1, landings);
            Assert.IsTrue(state.Grounded);
            Assert.AreEqual(0f, state.Position.Y, 1e-5f);
        }

        [Test]
        public void CannotJumpInTheAir()
        {
            Step(new CharacterInput { JumpPressed = true });
            Step(new CharacterInput());
            float vertical = state.Velocity.Y;

            Step(new CharacterInput { JumpPressed = true });

            Assert.IsFalse(state.JustJumped);
            Assert.Less(state.Velocity.Y, vertical);
        }

        [Test]
        public void JumpWhileCrouchedStandsUpInstead()
        {
            Step(new CharacterInput { CrouchPressed = true });
            Step(new CharacterInput { JumpPressed = true });

            Assert.AreEqual(Stance.Standing, state.Stance);
            Assert.IsFalse(state.JustJumped);
            Assert.IsTrue(state.Grounded);
        }

        [Test]
        public void AirControlIsWeakerThanGroundControl()
        {
            Step(new CharacterInput { JumpPressed = true });
            Step(new CharacterInput { MoveRight = 1f });
            float airSpeed = state.HorizontalSpeed;

            state = new CharacterState { Grounded = true };
            Step(new CharacterInput { MoveRight = 1f });

            Assert.Less(airSpeed, state.HorizontalSpeed);
        }

        [Test]
        public void FallsWithGravityUpToAMaximum()
        {
            state = new CharacterState { Position = new Vec3(0f, 500f, 0f), Grounded = false };

            Run(new CharacterInput(), 5f);

            Assert.IsFalse(state.Grounded);
            Assert.AreEqual(-tuning.MaxFallSpeed, state.Velocity.Y, 1e-3f);
        }

        // ------------------------------------------------------------------ MB.3

        private void UseMb3Rules()
        {
            tuning.SprintMaxAngle = 45f;
            tuning.BackwardFactor = 0.85f;
            tuning.CrouchAcceleration = 1.2f; // tarda 1 s en llegar a CrouchSpeed (1,2)
            tuning.TurnInPlaceSpeed = 360f;
            tuning.TurnInPlaceAngle = 30f;
            tuning.TurnInPlaceBelowSpeed = 0.5f;
        }

        [Test]
        public void SprintOnlyCountsGoingForward()
        {
            UseMb3Rules();
            Run(new CharacterInput { MoveRight = 1f, Sprint = true }, 2f);
            Assert.AreEqual(Gait.Jog, state.Gait, "de costado Shift no hace nada");
            Assert.AreEqual(tuning.JogSpeed, state.HorizontalSpeed, 1e-3f);

            state = new CharacterState { Grounded = true };
            Run(new CharacterInput { MoveForward = 1f, MoveRight = 0.9f, Sprint = true }, 2f);
            Assert.AreEqual(Gait.Sprint, state.Gait, "en diagonal hacia adelante (menos de 45°) corre");
        }

        [Test]
        public void GoingTowardsTheCameraIsSlower()
        {
            UseMb3Rules();
            Run(new CharacterInput { MoveForward = -1f, Sprint = true }, 2f);
            Assert.AreEqual(Gait.Jog, state.Gait);
            Assert.AreEqual(tuning.JogSpeed * 0.85f, state.HorizontalSpeed, 1e-3f);

            state = new CharacterState { Grounded = true };
            Run(new CharacterInput { MoveRight = 1f }, 2f);
            Assert.AreEqual(tuning.JogSpeed, state.HorizontalSpeed, 1e-3f, "de costado va a la velocidad normal");
        }

        [Test]
        public void CrouchedStartIsHeavy()
        {
            UseMb3Rules();
            Run(new CharacterInput { CrouchPressed = true }, Dt);
            Run(Forward(), 0.5f);
            Assert.Less(state.HorizontalSpeed, tuning.CrouchSpeed * 0.7f, "a medio segundo todavía no llegó");
            Run(Forward(), 1f);
            Assert.AreEqual(tuning.CrouchSpeed, state.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void StartingTheOtherWayTurnsFirst()
        {
            UseMb3Rules();
            state.FacingYaw = 180f;
            Run(Forward(), 0.2f);
            Assert.AreEqual(0f, state.HorizontalSpeed, 1e-4f, "mientras gira no avanza");
            Run(Forward(), 0.5f);
            Assert.Greater(state.HorizontalSpeed, tuning.JogSpeed * 0.9f);
            Assert.AreEqual(0f, state.FacingYaw, 1f);
        }

        [Test]
        public void ReversingWhileJoggingDoesNotStopToTurn()
        {
            UseMb3Rules();
            Run(Forward(), 1f);
            Run(new CharacterInput { MoveForward = -1f }, 0.5f);
            Assert.Less(state.Velocity.Z, -tuning.JogSpeed * 0.85f * 0.9f);
        }
    }
}
