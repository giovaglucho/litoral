using Litoral.Simulation.Movement;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class CharacterMotorTests
    {
        private const float Dt = 1f / 30f;

        private static MovementTuning Tuning() => new MovementTuning
        {
            WalkSpeed = 2f, RunSpeed = 6f, CrouchSpeed = 1f, GroundAcceleration = 20f, AirControl = 0.25f,
            JumpSpeed = 5f, Gravity = 20f, GroundStickSpeed = 2f, StandingHeight = 1.8f, CrouchingHeight = 1.1f,
        };

        private static void Run(CharacterMotor motor, MovementInput input, int steps, bool grounded = true, bool canStand = true)
        {
            for (int i = 0; i < steps; i++) motor.Step(input, grounded, canStand, Dt);
        }

        [Test]
        public void WalkingReachesWalkSpeedAndNotMore()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(0f, 1f, run: false, jump: false, crouch: false), 60);

            Assert.AreEqual(2f, motor.VelocityZ, 1e-4f);
            Assert.AreEqual(0f, motor.VelocityX, 1e-4f);
            Assert.IsFalse(motor.IsRunning);
        }

        [Test]
        public void AccelerationIsGradual()
        {
            var motor = new CharacterMotor(Tuning());
            motor.Step(new MovementInput(1f, 0f, false, false, false), true, true, Dt);

            Assert.AreEqual(20f * Dt, motor.VelocityX, 1e-4f);
        }

        [Test]
        public void DiagonalInputIsNotFaster()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(1f, 1f, false, false, false), 60);

            Assert.AreEqual(2f, motor.HorizontalSpeed, 1e-3f);
        }

        [Test]
        public void RunningReachesRunSpeed()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(0f, 1f, run: true, jump: false, crouch: false), 60);

            Assert.AreEqual(6f, motor.HorizontalSpeed, 1e-3f);
            Assert.IsTrue(motor.IsRunning);
        }

        [Test]
        public void CrouchingIsSlowAndCannotRun()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(0f, 1f, run: true, jump: false, crouch: true), 60);

            Assert.AreEqual(Stance.Crouching, motor.Stance);
            Assert.AreEqual(1f, motor.HorizontalSpeed, 1e-3f);
            Assert.AreEqual(1.1f, motor.Height, 1e-4f);
            Assert.IsFalse(motor.IsRunning);
        }

        [Test]
        public void StaysCrouchedUnderACeiling()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(0f, 0f, false, false, crouch: true), 1);
            Run(motor, new MovementInput(0f, 0f, false, false, crouch: false), 5, canStand: false);
            Assert.AreEqual(Stance.Crouching, motor.Stance);

            Run(motor, new MovementInput(0f, 0f, false, false, crouch: false), 1, canStand: true);
            Assert.AreEqual(Stance.Standing, motor.Stance);
        }

        [Test]
        public void JumpOnlyFromTheGround()
        {
            var motor = new CharacterMotor(Tuning());
            motor.Step(new MovementInput(0f, 0f, false, jump: true, crouch: false), grounded: false, canStand: true, Dt);
            Assert.IsFalse(motor.JumpedThisStep);
            Assert.Less(motor.VelocityY, 0f);

            motor.Step(new MovementInput(0f, 0f, false, jump: true, crouch: false), grounded: true, canStand: true, Dt);
            Assert.IsTrue(motor.JumpedThisStep);
            Assert.AreEqual(5f, motor.VelocityY, 1e-4f);
        }

        [Test]
        public void CannotJumpWhileCrouching()
        {
            var motor = new CharacterMotor(Tuning());
            motor.Step(new MovementInput(0f, 0f, false, jump: true, crouch: true), true, true, Dt);

            Assert.IsFalse(motor.JumpedThisStep);
        }

        [Test]
        public void GravityPullsDownInTheAir()
        {
            var motor = new CharacterMotor(Tuning());
            Run(motor, new MovementInput(0f, 0f, false, false, false), 15, grounded: false);

            Assert.AreEqual(-20f * Dt * 15, motor.VelocityY, 1e-3f);
        }

        [Test]
        public void AirControlIsWeakerThanGroundControl()
        {
            var ground = new CharacterMotor(Tuning());
            var air = new CharacterMotor(Tuning());
            var input = new MovementInput(1f, 0f, false, false, false);
            ground.Step(input, grounded: true, canStand: true, Dt);
            air.Step(input, grounded: false, canStand: true, Dt);

            Assert.AreEqual(ground.VelocityX * 0.25f, air.VelocityX, 1e-4f);
        }
    }
}
