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
        private CrowdCollision crowd;
        private ICharacterInputSource input;
        private Vector3 spawnPosition;
        private float spawnYaw;
        private Vector3 previousPosition;
        private float previousYaw;

        public CharacterState State => state;

        /// <summary>F3 parte A: los otros jugadores con los que choca (la red los pone en cada tick; sin red, ninguno).</summary>
        public CrowdCollision Crowd => crowd;
        public MovementTuning Tuning => tuning;
        public CharacterController Body => body;
        public MovementSettings Settings => settings;

        /// <summary>Cuántas veces cayó al piso desde que arrancó (la cámara y los sonidos lo miran para reaccionar).</summary>
        public int Landings { get; private set; }
        /// <summary>Velocidad hacia abajo (m/s) con la que tocó el piso la última vez.</summary>
        public float LastLandingSpeed { get; private set; }

        /// <summary>Eventos ocurridos desde el último frame dibujado (los consume la animación).</summary>
        /// <summary>Herramienta de prueba: vuela sin chocar, a la velocidad de <see cref="FlyVelocity"/>.</summary>
        public bool Flying { get; private set; }
        public Vector3 FlyVelocity { get; set; }

        public bool JumpedSinceLastRead { get; private set; }
        public bool LandedSinceLastRead { get; private set; }

        public void SetInputSource(ICharacterInputSource source)
        {
            input = source;
        }

        /// <summary>De dónde salen las órdenes ahora (la red la envuelve para guardarlas y mandarlas).</summary>
        public ICharacterInputSource InputSource => input;

        /// <summary>
        /// Red (F1): vuelve a aplicar un control ya jugado, sin eventos de animación ni sonido. Se usa al corregir la
        /// predicción: se pone el estado que dijo el servidor y se repiten los controles que el servidor todavía no vio.
        /// </summary>
        public void Resimulate(in CharacterInput command, float deltaTime)
        {
            CharacterMovementSystem.Tick(state, command, tuning, crowd, deltaTime);
            if (state.Position.Y < respawnBelowY) ResetToSpawn();
        }

        /// <summary>Por debajo de esta altura vuelve a su lugar (el servidor hace lo mismo).</summary>
        public float RespawnBelowY => respawnBelowY;

        /// <summary>El juego lo llevó a otro lugar (un viaje): la red se lo cuenta al servidor.</summary>
        public event System.Action<Vector3, float> Teleported;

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
            Teleported?.Invoke(position, yaw);
        }

        public void StartFlying()
        {
            Flying = true;
            FlyVelocity = Vector3.zero;
            body.enabled = false;
        }

        /// <summary>Deja de volar y apoya los pies en <paramref name="landing"/>.</summary>
        public void StopFlying(Vector3 landing)
        {
            Flying = false;
            FlyVelocity = Vector3.zero;
            body.enabled = true;
            Teleport(landing, state.FacingYaw);
        }

        private void Awake()
        {
            tuning = settings.ToTuning();
            input ??= inputSource as ICharacterInputSource;
            collision = new UnityCharacterCollision(body);
            body.radius = settings.Radius;
            crowd = new CrowdCollision(collision, settings.Radius);
            spawnPosition = transform.position;
            spawnYaw = transform.eulerAngles.y;
            ResetToSpawn();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        /// <summary>Ticks simulados desde que arrancó (la red lo usa para saber si un viaje pasó antes o después del movimiento).</summary>
        public uint TicksSimulated { get; private set; }

        private void OnTick(float deltaTime)
        {
            TicksSimulated++;
            previousPosition = state.Position.ToUnity();
            previousYaw = state.FacingYaw;

            if (Flying)
            {
                input?.NextTick(state, shoulderCamera.Yaw, shoulderCamera.Pitch); // descarta saltos y agachadas sueltos
                Vector3 next = state.Position.ToUnity() + FlyVelocity * deltaTime;
                Vector3 flat = new Vector3(FlyVelocity.x, 0f, FlyVelocity.z);
                state.Position = next.ToSimulation();
                state.Velocity = flat.ToSimulation();
                state.Grounded = true;
                if (flat.sqrMagnitude > 0.01f) state.FacingYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                body.transform.position = next;
                return;
            }

            CharacterInput command = input != null
                ? input.NextTick(state, shoulderCamera.Yaw, shoulderCamera.Pitch)
                : new CharacterInput { LookYaw = shoulderCamera.Yaw };
            float fallSpeed = -state.Velocity.Y;
            CharacterMovementSystem.Tick(state, command, tuning, crowd, deltaTime);
            if (state.JustLanded)
            {
                Landings++;
                LastLandingSpeed = fallSpeed;
            }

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
