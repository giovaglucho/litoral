using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Personaje que no maneja el jugador (empleado, policía IA). La simulación le da el estado
    /// en cada tick (<see cref="Push"/>) y acá se dibuja interpolado, igual que el jugador.
    /// </summary>
    public sealed class NpcCharacter : MonoBehaviour, ICharacterView
    {
        [SerializeField] private SimulationRunner runner;

        private CharacterState state;
        private Vector3 previousPosition;
        private float previousYaw;
        private bool hasState;
        private bool jumped;

        public CharacterState State => state ??= new CharacterState
        {
            Position = transform.position.ToSimulation(),
            FacingYaw = transform.eulerAngles.y,
            Grounded = true,
        };

        public MovementTuning Tuning { get; set; }
        public bool JumpedSinceLastRead => jumped;
        public void ClearEvents() => jumped = false;

        public void Setup(SimulationRunner simulationRunner, MovementTuning tuning)
        {
            runner = simulationRunner;
            Tuning = tuning;
        }

        /// <summary>El próximo estado se dibuja directo, sin interpolar desde el anterior (aparece en otro lugar).</summary>
        public void Snap() => hasState = false;

        /// <summary>Antes del tick: guarda dónde estaba (la simulación modifica el mismo estado).</summary>
        public void BeforeTick()
        {
            if (!hasState) return;
            previousPosition = state.Position.ToUnity();
            previousYaw = state.FacingYaw;
        }

        /// <summary>Después del tick: el estado nuevo (si es el primero, salta directo ahí).</summary>
        public void AfterTick(CharacterState next)
        {
            if (!hasState)
            {
                previousPosition = next.Position.ToUnity();
                previousYaw = next.FacingYaw;
            }
            state = next;
            hasState = true;
            if (next.JustJumped) jumped = true;
        }

        private void Update()
        {
            if (!hasState || runner == null) return;
            float alpha = runner.InterpolationAlpha;
            transform.SetPositionAndRotation(
                Vector3.Lerp(previousPosition, state.Position.ToUnity(), alpha),
                Quaternion.Euler(0f, Mathf.LerpAngle(previousYaw, state.FacingYaw, alpha), 0f));
        }
    }
}