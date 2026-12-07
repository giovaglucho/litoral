using Litoral.Client.Cameras;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Personaje del jugador: en cada tick le pide la orden a la fuente de input, corre la simulación
    /// de movimiento y, en cada frame, dibuja el modelo interpolado entre el tick anterior y el actual.
    /// </summary>
    public sealed class PlayerCharacter : MonoBehaviour, ICharacterView
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private SimulationRunner runner;
        [SerializeField] private CharacterController body;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private MonoBehaviour inputSource;
        [Tooltip("Si cae por debajo de esta altura, vuelve al punto de partida.")]
        [SerializeField] private float respawnBelowY = -20f;

        private CharacterState state;
        private MovementTuning tuning;
        private UnityCharacterCollision collision;
        private ICharacterInputSource input;
        private Vector3 spawnPosition;
        private float spawnYaw;
        private Vector3 previousPosition;
        private float previousYaw;

        public CharacterState State => state;
        public MovementTuning Tuning => tuning;
        public CharacterController Body => body;

        /// <summary>Eventos ocurridos desde el último frame dibujado (los consume la animación).</summary>
        public bool JumpedSinceLastRead { get; private set; }
        public bool LandedSinceLastRead { get; private set; }

        public void SetInputSource(ICharacterInputSource source)
        {
            input = source;
        }

        public void ClearEvents()
        {
            JumpedSinceLastRead = false;
            LandedSinceLastRead = false;
        }

        /// <summary>Lleva al personaje a otro lugar (y lo deja como nuevo punto de reaparición).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            spawnPosition = position;
            spawnYaw = yaw;
            ResetToSpawn();
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private void Awake()
        {
            tuning = settings.ToTuning();
            input ??= inputSource as ICharacterInputSource;
            collision = new UnityCharacterCollision(body);
            body.radius = settings.Radius;
            spawnPosition = transform.position;
            spawnYaw = transform.eulerAngles.y;
            ResetToSpawn();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void OnTick(float deltaTime)
        {
            previousPosition = state.Position.ToUnity();
            previousYaw = state.FacingYaw;

            CharacterInput command = input != null
                ? input.NextTick(state, shoulderCamera.Yaw, shoulderCamera.Pitch)
                : new CharacterInput { LookYaw = shoulderCamera.Yaw };
            CharacterMovementSystem.Tick(state, command, tuning, collision, deltaTime);

            if (state.JustJumped) JumpedSinceLastRead = true;
            if (state.JustLanded) LandedSinceLastRead = true;
            if (state.Position.Y < respawnBelowY) ResetToSpawn();
        }

        private void Update()
        {
            float alpha = runner.InterpolationAlpha;
            transform.SetPositionAndRotation(
                Vector3.Lerp(previousPosition, state.Position.ToUnity(), alpha),
                Quaternion.Euler(0f, Mathf.LerpAngle(previousYaw, state.FacingYaw, alpha), 0f));
        }

        private void ResetToSpawn()
        {
            state = new CharacterState { Position = spawnPosition.ToSimulation(), FacingYaw = spawnYaw };
            collision.Teleport(spawnPosition);
            previousPosition = spawnPosition;
            previousYaw = spawnYaw;
        }
    }
}
