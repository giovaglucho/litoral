using System;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// Reglas del movimiento a pie, un tick a la vez: paso (caminar, trotar, correr, agachado, apuntando),
    /// giro del cuerpo, salto, gravedad y postura. Los choques los resuelve <see cref="ICharacterCollision"/>.
    /// </summary>
    public static class CharacterMovementSystem
    {
        private const float MoveDeadZone = 0.1f;

        public static void Tick(CharacterState state, in CharacterInput input, MovementTuning tuning,
            ICharacterCollision collision, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (tuning == null) throw new ArgumentNullException(nameof(tuning));
            if (collision == null) throw new ArgumentNullException(nameof(collision));

            state.JustJumped = false;
            state.JustLanded = false;

            bool stoodUp = UpdateStance(state, input, tuning, collision);
            state.Aiming = input.Aim;

            Vec3 wishDirection = WishDirection(input, out float wishAmount);
            state.Gait = ChooseGait(state, input, wishAmount);
            float targetSpeed = SpeedFor(state.Gait, tuning) * wishAmount;

            UpdateHorizontalVelocity(state, wishDirection * targetSpeed, tuning, deltaTime);
            UpdateFacing(state, input, wishDirection, wishAmount, tuning, deltaTime);
            // Si saltar sirvió para pararse, en este tick no salta.
            UpdateVerticalVelocity(state, input.JumpPressed && !stoodUp, tuning, deltaTime);

            bool wasGrounded = state.Grounded;
            CollisionResult result = collision.Move(state.Position, state.Velocity * deltaTime, HeightOf(state, tuning));
            state.Position = result.Position;
            state.Grounded = result.Grounded && state.Velocity.Y <= 0f;

            if (state.Grounded)
            {
                if (!wasGrounded) state.JustLanded = true;
                state.AirTime = 0f;
                state.Velocity = state.Velocity.WithY(0f);
            }
            else
            {
                state.AirTime += deltaTime;
                if (result.HitCeiling && state.Velocity.Y > 0f) state.Velocity = state.Velocity.WithY(0f);
            }
        }

        public static float HeightOf(CharacterState state, MovementTuning tuning) =>
            state.Stance == Stance.Crouching ? tuning.CrouchingHeight : tuning.StandingHeight;

        /// <summary>Cambia la postura. Devuelve true si el personaje se paró en este tick.</summary>
        private static bool UpdateStance(CharacterState state, in CharacterInput input, MovementTuning tuning,
            ICharacterCollision collision)
        {
            bool wantsToggle = input.CrouchPressed;
            // Saltar o correr estando agachado: primero se para.
            bool wantsUp = state.Stance == Stance.Crouching && (input.JumpPressed || (input.Sprint && !input.Aim));

            if (state.Stance == Stance.Standing)
            {
                if (wantsToggle && state.Grounded) state.Stance = Stance.Crouching;
                return false;
            }

            if ((wantsToggle || wantsUp) && collision.HasRoom(state.Position, tuning.StandingHeight))
            {
                state.Stance = Stance.Standing;
                return true;
            }

            return false;
        }

        private static Vec3 WishDirection(in CharacterInput input, out float amount)
        {
            float x = Clamp(input.MoveRight, -1f, 1f);
            float z = Clamp(input.MoveForward, -1f, 1f);
            float length = MathF.Sqrt(x * x + z * z);
            if (length < MoveDeadZone)
            {
                amount = 0f;
                return Vec3.Zero;
            }

            // En diagonal no se va más rápido.
            amount = MathF.Min(length, 1f);
            return Angles.RotateByHeading(x / length, z / length, input.LookYaw);
        }

        private static Gait ChooseGait(CharacterState state, in CharacterInput input, float wishAmount)
        {
            if (wishAmount <= 0f) return Gait.Still;
            if (state.Stance == Stance.Crouching) return Gait.Crouch;
            if (input.Aim) return Gait.AimWalk;
            if (input.Walk) return Gait.Walk;
            if (input.Sprint) return Gait.Sprint;
            return Gait.Jog;
        }

        private static float SpeedFor(Gait gait, MovementTuning tuning)
        {
            switch (gait)
            {
                case Gait.Walk: return tuning.WalkSpeed;
                case Gait.Jog: return tuning.JogSpeed;
                case Gait.Sprint: return tuning.SprintSpeed;
                case Gait.Crouch: return tuning.CrouchSpeed;
                case Gait.AimWalk: return tuning.AimWalkSpeed;
                default: return 0f;
            }
        }

        private static void UpdateHorizontalVelocity(CharacterState state, Vec3 targetVelocity, MovementTuning tuning,
            float deltaTime)
        {
            Vec3 current = state.Velocity.Horizontal;
            float rate;
            if (!state.Grounded) rate = tuning.AirAcceleration;
            else if (targetVelocity.HorizontalLength < current.HorizontalLength) rate = tuning.GroundDeceleration;
            else rate = tuning.GroundAcceleration;

            Vec3 next = Vec3.MoveTowards(current, targetVelocity, rate * deltaTime);
            state.Velocity = next.WithY(state.Velocity.Y);
        }

        private static void UpdateFacing(CharacterState state, in CharacterInput input, Vec3 wishDirection,
            float wishAmount, MovementTuning tuning, float deltaTime)
        {
            float maxTurn = tuning.TurnSpeed * deltaTime;
            if (input.Aim)
            {
                // Apuntando, el cuerpo mira hacia donde mira la cámara y se camina de costado.
                state.FacingYaw = Angles.MoveTowards(state.FacingYaw, input.LookYaw, maxTurn * 2f);
            }
            else if (wishAmount > 0f)
            {
                float heading = Angles.HeadingOf(wishDirection.X, wishDirection.Z);
                state.FacingYaw = Angles.MoveTowards(state.FacingYaw, heading, maxTurn);
            }
        }

        private static void UpdateVerticalVelocity(CharacterState state, bool jump, MovementTuning tuning,
            float deltaTime)
        {
            float vertical;
            if (state.Grounded && jump && state.Stance == Stance.Standing)
            {
                vertical = tuning.JumpSpeed;
                state.Grounded = false;
                state.JustJumped = true;
            }
            else if (state.Grounded)
            {
                // Empuje chico hacia abajo para seguir pegado al piso en bajadas y escalones.
                vertical = -tuning.GroundStickSpeed;
            }
            else
            {
                vertical = MathF.Max(state.Velocity.Y - tuning.Gravity * deltaTime, -tuning.MaxFallSpeed);
            }

            state.Velocity = state.Velocity.WithY(vertical);
        }

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
