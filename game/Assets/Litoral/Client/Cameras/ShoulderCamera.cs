using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using Litoral.Client.Options;
using UnityEngine;
using UnityEngine.Rendering;

namespace Litoral.Client.Cameras
{
    /// <summary>
    /// Cámara en tercera persona al hombro. El mouse gira la cámara; Q cambia de hombro;
    /// al apuntar (clic derecho) se acerca y cierra el campo de visión. Si hay una pared
    /// entre el personaje y la cámara, la cámara se acerca para no atravesarla.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ShoulderCamera : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter target;
        [SerializeField] private Camera viewCamera;

        [Header("Mouse")]
        [SerializeField] private float sensitivity = 2.2f;
        [SerializeField] private float minPitch = -60f;
        [SerializeField] private float maxPitch = 70f;

        [Header("Encuadre normal")]
        [Tooltip("Altura del punto que sigue la cámara, sobre los pies (parado).")]
        [SerializeField] private float pivotHeight = 1.6f;
        [SerializeField] private float crouchPivotHeight = 1.15f;
        [Tooltip("x: hacia el hombro, y: arriba, z: atrás (negativo).")]
        [SerializeField] private Vector3 offset = new Vector3(0.6f, 0.35f, -4.2f);
        [SerializeField] private float fieldOfView = 60f;

        [Header("Encuadre apuntando")]
        [SerializeField] private Vector3 aimOffset = new Vector3(0.65f, 0.1f, -1.7f);
        [SerializeField] private float aimFieldOfView = 48f;

        [Header("Suavizado y choques")]
        [SerializeField] private float blendSpeed = 10f;
        [SerializeField] private float collisionRadius = 0.2f;
        [Tooltip("Si la cámara queda más cerca que esto de la cabeza, el personaje se oculta (solo se ve su sombra).")]
        [SerializeField] private float hideCharacterDistance = 0.7f;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float side = 1f;
        private float smoothedSide = 1f;
        private float aimBlend;
        private float currentPivotHeight;
        private float currentLength = -1f;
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
            characterRenderers = target.GetComponentsInChildren<Renderer>();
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
                Pitch = Mathf.Clamp(Pitch - vertical * speed, minPitch, maxPitch);
                if (Input.GetKeyDown(KeyCode.Q)) SwapShoulder();
            }

            float blend = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
            aimBlend = Mathf.Lerp(aimBlend, state.Aiming ? 1f : 0f, blend);
            smoothedSide = Mathf.Lerp(smoothedSide, side, blend);
            float wantedHeight = state.Stance == Stance.Crouching ? crouchPivotHeight : pivotHeight;
            currentPivotHeight = Mathf.Lerp(currentPivotHeight, wantedHeight, blend);

            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 local = Vector3.Lerp(offset, aimOffset, aimBlend);
            Vector3 pivot = target.transform.position + Vector3.up * currentPivotHeight;
            Vector3 desired = pivot + rotation * new Vector3(local.x * smoothedSide, local.y, local.z);

            // Si algo se interpone entre la cabeza del personaje y la cámara (pared, techo bajo),
            // la cámara se acerca por esa misma línea para no perderlo de vista.
            Vector3 path = desired - pivot;
            Vector3 free = path * SafeDistance(pivot, path);

            // Bajo un techo bajo conviene más bajar la cámara a la altura de la cabeza que pegarla.
            if (free.sqrMagnitude < path.sqrMagnitude * 0.6f)
            {
                Vector3 low = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(local.x * smoothedSide, 0f, local.z);
                Vector3 lowFree = low * SafeDistance(pivot, low);
                if (lowFree.sqrMagnitude > free.sqrMagnitude) free = lowFree;
            }

            // Acercarse de golpe ante una pared; alejarse de a poco. El giro con el mouse es inmediato.
            float freeLength = free.magnitude;
            currentLength = currentLength < 0f || freeLength < currentLength
                ? freeLength
                : Mathf.Lerp(currentLength, freeLength, blend);
            Vector3 direction = freeLength > 1e-4f ? free / freeLength : path.normalized;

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

        /// <summary>Fracción (0 a 1) del recorrido que se puede hacer sin chocar.</summary>
        private float SafeDistance(Vector3 from, Vector3 path)
        {
            float length = path.magnitude;
            if (length < 1e-4f) return 1f;

            int count = Physics.SphereCastNonAlloc(from, collisionRadius, path / length, hits, length, ~0,
                QueryTriggerInteraction.Ignore);
            float nearest = length;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider == target.Body) continue;
                if (hits[i].distance > 0f && hits[i].distance < nearest) nearest = hits[i].distance;
            }
            return Mathf.Clamp01((nearest - 0.05f) / length);
        }
    }
}
