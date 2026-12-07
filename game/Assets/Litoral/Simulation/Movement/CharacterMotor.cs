using System;

namespace Litoral.Simulation.Movement
{
    /// <summary>
    /// Reglas del movimiento a pie: velocidades, aceleración, salto, gravedad y postura.
    /// No sabe de colisiones: quien lo usa le dice si está en el piso y si hay lugar
    /// para pararse, y aplica la velocidad resultante con su propio motor de física.
    /// </summary>
    public sealed class CharacterMotor
    {
        private readonly MovementTuning tuning;

        public CharacterMotor(MovementTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public float VelocityZ { get; private set; }
        public Stance Stance { get; private set; } = Stance.Standing;

        /// <summary>Saltó en el último paso (para animación y sonido).</summary>
        public bool JumpedThisStep { get; private set; }

        public bool IsRunning { get; private set; }

        public float HorizontalSpeed => (float)Math.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ);

        public float Height => Stance == Stance.Crouching ? tuning.CrouchingHeight : tuning.StandingHeight;

        /// <param name="grounded">Está apoyado en el piso al empezar el paso.</param>
        /// <param name="canStand">Hay lugar arriba para pararse (sin techo encima).</param>
        public void Step(MovementInput input, bool grounded, bool canStand, float deltaSeconds)
        {
            if (deltaSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            JumpedThisStep = false;

            UpdateStance(input.Crouch, canStand);
            UpdateHorizontal(input, grounded, deltaSeconds);
            UpdateVertical(input.Jump, grounded, deltaSeconds);
        }

        private void UpdateStance(bool crouchHeld, bool canStand)
        {
            if (crouchHeld) Stance = Stance.Crouching;
            else if (Stance == Stance.Crouching && canStand) Stance = Stance.Standing;
        }

        private void UpdateHorizontal(MovementInput input, bool grounded, float dt)
        {
            float x = input.MoveX, z = input.MoveZ;
            float length = (float)Math.Sqrt(x * x + z * z);
            if (length > 1f)
            {
                x /= length;
                z /= length;
            }

            bool wantsRun = input.Run && Stance == Stance.Standing && length > 0.01f;
            float speed = Stance == Stance.Crouching ? tuning.CrouchSpeed : wantsRun ? tuning.RunSpeed : tuning.WalkSpeed;
            float targetX = x * speed, targetZ = z * speed;

            float acceleration = grounded ? tuning.GroundAcceleration : tuning.GroundAcceleration * tuning.AirControl;
            float maxChange = acceleration * dt;
            float dx = targetX - VelocityX, dz = targetZ - VelocityZ;
            float difference = (float)Math.Sqrt(dx * dx + dz * dz);
            if (difference <= maxChange || difference < 1e-6f)
            {
                VelocityX = targetX;
                VelocityZ = targetZ;
            }
            else
            {
                VelocityX += dx / difference * maxChange;
                VelocityZ += dz / difference * maxChange;
            }

            IsRunning = wantsRun && HorizontalSpeed > tuning.WalkSpeed + 0.01f;
        }

        private void UpdateVertical(bool jumpPressed, bool grounded, float dt)
        {
            if (grounded && jumpPressed && Stance == Stance.Standing)
            {
                VelocityY = tuning.JumpSpeed;
                JumpedThisStep = true;
            }
            else if (grounded && VelocityY <= 0f)
            {
                VelocityY = -tuning.GroundStickSpeed;
            }
            else
            {
                VelocityY -= tuning.Gravity * dt;
            }
        }
    }
}
