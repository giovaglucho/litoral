using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using Litoral.Client.Options;
using UnityEngine;
using UnityEngine.Rendering;

namespace Litoral.Client.Cameras
{
    /// <summary>
    /// Cámara en tercera persona al hombro (MB.2, medida contra el género y adaptada). Orbita alrededor de un punto a
    /// la altura de la cabeza, a 2,2 m, corrida al hombro: el personaje ocupa unos tres cuartos del alto de la
    /// pantalla. El mouse la gira; Q cambia de hombro; al apuntar (clic derecho) se acerca y cierra el campo de visión.
    /// Mirando hacia arriba se acerca y baja hacia los pies sin dejar de apuntar al personaje y sin entrar en el piso.
    /// Solo la frenan las cosas grandes (paredes, techos, pisos, autos): barandas, rejas, plantas y gente están en
    /// capas que atraviesa (<see cref="CameraLayers"/>). Adentro de un local (<see cref="InteriorVolume"/>) se
    /// acerca más. Sigue los saltos con un retraso corto.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ShoulderCamera : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter target;
        [SerializeField] private Camera viewCamera;

        [Header("Mouse")]
        [SerializeField] private float sensitivity = 2.2f;
        [Tooltip("Inclinación mínima (negativo = mirando hacia arriba).")]
        [SerializeField] private float minPitch = -30f;
        [Tooltip("Inclinación máxima (mirando hacia abajo).")]
        [SerializeField] private float maxPitch = 60f;

        [Header("Encuadre normal")]
        [Tooltip("Altura del punto que sigue la cámara, sobre los pies (parado).")]
        [SerializeField] private float pivotHeight = 1.7f;
        [SerializeField] private float crouchPivotHeight = 1.2f;
        [Tooltip("Distancia de la cámara al punto que sigue.")]
        [SerializeField] private float distance = 2.2f;
        [Tooltip("Corrimiento hacia el hombro.")]
        [SerializeField] private float shoulder = 0.45f;
        [Tooltip("Campo de visión vertical (grados).")]
        [SerializeField] private float fieldOfView = 58f;

        [Header("Adentro de un local")]
        [SerializeField] private float interiorDistance = 1.6f;
        [SerializeField] private float interiorShoulder = 0.3f;

        [Header("Encuadre apuntando")]
        [SerializeField] private float aimDistance = 1.3f;
        [SerializeField] private float aimShoulder = 0.55f;
        [SerializeField] private float aimFieldOfView = 46f;

        [Header("Mirando hacia arriba")]
        [Tooltip("Qué parte de la distancia queda con la inclinación mínima (se acerca a los pies).")]
        [SerializeField] private float lookUpDistanceFactor = 0.7f;
        [Tooltip("Altura mínima de la cámara sobre los pies del personaje.")]
        [SerializeField] private float minHeightAboveFeet = 0.35f;

        [Header("Suavizado y choques")]
        [SerializeField] private float blendSpeed = 10f;
        [Tooltip("Retraso de la cámara al saltar o caer (s).")]
        [SerializeField] private float verticalLag = 0.1f;
        [SerializeField] private float collisionRadius = 0.18f;
        [Tooltip("Si la cámara queda más cerca que esto de la cabeza, el personaje se oculta (solo se ve su sombra).")]
        [SerializeField] private float hideCharacterDistance = 0.35f;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float side = 1f;
        private float smoothedSide = 1f;
        private float aimBlend;
        private float interiorBlend;
        private float currentPivotHeight;
        private float followY;
        private float followYVelocity;
        private float currentLength = -1f;
        private int blockingMask;
        private int seenLandings;
        private float landingTime = -1f;
        private Renderer[] characterRenderers;
        private bool characterHidden;

        public float Yaw { get; set; }
        public float Pitch { get; set; } = 8f;

        /// <summary>Si es true, el mouse y el teclado no mueven la cámara (la maneja la demo).</summary>
        public bool ExternalControl { get; set; }

        public bool RightShoulder => side > 0f;

        public void SwapShoulder() => side = -side;

        private void Start()
        {
            Yaw = target.transform.eulerAngles.y;
            currentPivotHeight = pivotHeight;
            followY = target.transform.position.y;
            blockingMask = CameraLayers.Blocking;
            characterRenderers = target.GetComponentsInChildren<Renderer>();
        }

        /// <summary>
        /// Toque de cámara al caer (MB.3): baja y vuelve en el tiempo de la hundida del personaje. Más fuerte cuanto más
        /// rápido cae (un salto en el lugar llega a ~3,8 m/s; desde 6 m/s, todo).
        /// </summary>
        private float LandingDip()
        {
            MovementSettings settings = target.Settings;
            if (settings == null || settings.LandingSeconds <= 0f) return 0f;
            if (target.Landings != seenLandings)
            {
                seenLandings = target.Landings;
                if (target.LastLandingSpeed > 2f) landingTime = 0f;
            }
            if (landingTime < 0f) return 0f;
            landingTime += Time.deltaTime;
            float t = landingTime / settings.LandingSeconds;
            if (t >= 1f)
            {
                landingTime = -1f;
                return 0f;
            }
            float strength = Mathf.Clamp01(target.LastLandingSpeed / 6f);
            return settings.LandingCameraDip * strength * Mathf.Sin(Mathf.PI * t);
        }

        private void LateUpdate()
        {
            CharacterState state = target.State;
            if (!ExternalControl && Cursor.lockState == CursorLockMode.Locked)
            {
                // Opciones del jugador: sensibilidad (de la mitad al doble) e invertir el eje vertical.
                float speed = sensitivity * GameOptions.Sensitivity;
                float vertical = Input.GetAxisRaw("Mouse Y") * (GameOptions.InvertY ? -1f : 1f);
                Yaw += Input.GetAxisRaw("Mouse X") * speed;
                Pitch -= vertical * speed;
                if (Input.GetKeyDown(KeyCode.Q)) SwapShoulder();
            }
            Pitch = Mathf.Clamp(Pitch, minPitch, maxPitch);

            float blend = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
            Vector3 feet = target.transform.position;
            aimBlend = Mathf.Lerp(aimBlend, state.Aiming ? 1f : 0f, blend);
            interiorBlend = Mathf.Lerp(interiorBlend, InteriorVolume.AnyContains(feet + Vector3.up) ? 1f : 0f, blend);
            smoothedSide = Mathf.Lerp(smoothedSide, side, blend);
            float wantedHeight = state.Stance == Stance.Crouching ? crouchPivotHeight : pivotHeight;
            currentPivotHeight = Mathf.Lerp(currentPivotHeight, wantedHeight, blend);

            // Al saltar o caer la cámara acompaña con un retraso corto; nunca se queda más de medio metro atrás.
            followY = Mathf.SmoothDamp(followY, feet.y, ref followYVelocity, verticalLag);
            followY = Mathf.Clamp(followY, feet.y - 0.5f, feet.y + 0.5f);
            Vector3 pivot = new Vector3(feet.x, followY + currentPivotHeight - LandingDip(), feet.z);

            // Distancia y hombro: normal, adentro de un local o apuntando.
            float length = Mathf.Lerp(distance, interiorDistance, interiorBlend);
            float offsetSide = Mathf.Lerp(shoulder, interiorShoulder, interiorBlend);
            length = Mathf.Lerp(length, aimDistance, aimBlend);
            offsetSide = Mathf.Lerp(offsetSide, aimShoulder, aimBlend);
            // Mirando hacia arriba se acerca (y por la órbita baja hacia los pies) sin dejar de apuntar al personaje.
            if (Pitch < 0f && minPitch < 0f) length *= Mathf.Lerp(1f, lookUpDistanceFactor, Pitch / minPitch);

            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            float allowed = CameraArm.Solve(pivot, followY, rotation, length, offsetSide * smoothedSide, minHeightAboveFeet,
                collisionRadius, blockingMask, target.Body, hits, out Vector3 direction);

            // Acercarse de golpe ante una pared; alejarse de a poco. El giro con el mouse es inmediato.
            currentLength = currentLength < 0f || allowed < currentLength ? allowed : Mathf.Lerp(currentLength, allowed, blend);

            transform.SetPositionAndRotation(pivot + direction * currentLength, rotation);
            SetCharacterHidden(currentLength < hideCharacterDistance);
            viewCamera.fieldOfView = Mathf.Lerp(fieldOfView, aimFieldOfView, aimBlend);
        }

        private void SetCharacterHidden(bool hidden)
        {
            if (hidden == characterHidden) return;
            characterHidden = hidden;
            foreach (Renderer renderer in characterRenderers)
            {
                renderer.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}
