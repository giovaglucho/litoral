using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Pasa el estado del movimiento al Animator. Para que los pies no patinen, la velocidad
    /// se traduce a la velocidad "natural" de cada animación y se ajusta el ritmo de reproducción.
    /// Las velocidades naturales vienen de <see cref="LocomotionClipSpeeds"/> en el modelo.
    /// </summary>
    public sealed class CharacterAnimatorDriver : MonoBehaviour
    {
        public static readonly int BlendId = Animator.StringToHash("Velocidad");
        public static readonly int RateId = Animator.StringToHash("Ritmo");
        public static readonly int CrouchedId = Animator.StringToHash("Agachado");
        public static readonly int AirborneId = Animator.StringToHash("EnElAire");
        public static readonly int JumpId = Animator.StringToHash("Saltar");

        [Tooltip("Un PlayerCharacter o un NpcCharacter.")]
        [SerializeField] private MonoBehaviour character;
        [SerializeField] private Animator animator;

        [Tooltip("Segundos en el aire antes de pasar a la animación de caída (evita parpadeos en escalones).")]
        [SerializeField] private float airborneDelay = 0.15f;
        [SerializeField] private float smoothing = 12f;

        private LocomotionClipSpeeds clipSpeeds;
        private ICharacterView view;
        private float smoothedSpeed;
        private float smoothedSigned;

        /// <summary>Para armarlo en el juego (jugadores remotos): llamar antes de que el objeto se active.</summary>
        public void Bind(MonoBehaviour characterView, Animator characterAnimator)
        {
            character = characterView;
            animator = characterAnimator;
        }

        private void Awake()
        {
            clipSpeeds = animator.GetComponent<LocomotionClipSpeeds>();
            view = (ICharacterView)character;
        }

        private void Update()
        {
            CharacterState state = view.State;
            MovementTuning tuning = view.Tuning;
            if (tuning == null) return;

            float blend = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, state.HorizontalSpeed, blend);

            // Apuntando se puede caminar para atrás: la animación se reproduce al revés.
            Vector3 velocity = new Vector3(state.Velocity.X, 0f, state.Velocity.Z);
            Vector3 facing = Quaternion.Euler(0f, state.FacingYaw, 0f) * Vector3.forward;
            float direction = Vector3.Dot(velocity, facing) < -0.3f * velocity.magnitude ? -1f : 1f;
            smoothedSigned = Mathf.Lerp(smoothedSigned, direction, blend);

            bool crouched = state.Stance == Stance.Crouching;
            float natural = crouched
                ? smoothedSpeed / Mathf.Max(tuning.CrouchSpeed, 0.01f) * clipSpeeds.Crouch
                : ToNatural(smoothedSpeed, tuning);
            float rate = natural > 0.05f ? Mathf.Clamp(smoothedSpeed / natural, 0.5f, 2f) : 1f;

            animator.SetFloat(BlendId, natural);
            animator.SetFloat(RateId, rate * Mathf.Sign(smoothedSigned == 0f ? 1f : smoothedSigned));
            animator.SetBool(CrouchedId, crouched);
            animator.SetBool(AirborneId, !state.Grounded && (state.AirTime > airborneDelay || state.Velocity.Y > 0f));
            if (view.JumpedSinceLastRead) animator.SetTrigger(JumpId);
            view.ClearEvents();
        }

        /// <summary>Convierte una velocidad del juego en la escala de velocidades de las animaciones.</summary>
        private float ToNatural(float speed, MovementTuning tuning)
        {
            if (speed <= tuning.WalkSpeed) return Remap(speed, 0f, tuning.WalkSpeed, 0f, clipSpeeds.Walk);
            if (speed <= tuning.JogSpeed) return Remap(speed, tuning.WalkSpeed, tuning.JogSpeed, clipSpeeds.Walk, clipSpeeds.Jog);
            return Remap(speed, tuning.JogSpeed, tuning.SprintSpeed, clipSpeeds.Jog, clipSpeeds.Sprint);
        }

        private static float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            float t = fromMax > fromMin ? Mathf.Clamp01((value - fromMin) / (fromMax - fromMin)) : 1f;
            return Mathf.Lerp(toMin, toMax, t);
        }
    }
}
