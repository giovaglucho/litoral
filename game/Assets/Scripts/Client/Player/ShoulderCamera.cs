using UnityEngine;

namespace Litoral.Client.Player
{
    /// <summary>
    /// Cámara en tercera persona sobre el hombro: gira con el mouse (clic para capturarlo),
    /// se acerca si hay una pared detrás y abre un poco el campo de visión al correr.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ShoulderCamera : MonoBehaviour
    {
        [SerializeField] private ThirdPersonController target;
        [SerializeField] private float distance = 3.2f;
        [SerializeField] private float shoulderOffset = 0.6f;
        [SerializeField] private float pivotBelowHead = 0.2f;
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float minPitch = -40f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private float runFieldOfViewBoost = 6f;

        private Camera cameraComponent;
        private float baseFieldOfView;
        private float yaw;
        private float pitch = 10f;
        private float side = 1f;
        private float sideBlend = 1f;
        private float currentDistance;
        private float pivotHeight;

        public void Configure(ThirdPersonController followTarget)
        {
            target = followTarget;
        }

        private void Start()
        {
            cameraComponent = GetComponent<Camera>();
            baseFieldOfView = cameraComponent.fieldOfView;
            yaw = target.transform.eulerAngles.y;
            currentDistance = distance;
            pivotHeight = target.CurrentHeight - pivotBelowHead;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, minPitch, maxPitch);
            }
            if (Input.GetKeyDown(KeyCode.Q)) side = -side;
            sideBlend = Mathf.MoveTowards(sideBlend, side, dt * 6f);

            pivotHeight = Mathf.Lerp(pivotHeight, target.CurrentHeight - pivotBelowHead, 1f - Mathf.Exp(-12f * dt));
            Vector3 pivot = target.transform.position + Vector3.up * pivotHeight;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 shoulder = pivot + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (shoulderOffset * sideBlend);

            // Si algo tapa, acercar al instante; al liberarse, alejar suave.
            float wanted = distance;
            Vector3 back = rotation * Vector3.back;
            int mask = ~(1 << target.gameObject.layer);
            if (Physics.SphereCast(shoulder, collisionRadius, back, out RaycastHit hit, distance, mask, QueryTriggerInteraction.Ignore))
            {
                wanted = Mathf.Max(0.3f, hit.distance);
            }
            currentDistance = wanted < currentDistance ? wanted : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-4f * dt));

            transform.SetPositionAndRotation(shoulder + back * currentDistance, rotation);

            float fov = baseFieldOfView + (target.Motor != null && target.Motor.IsRunning ? runFieldOfViewBoost : 0f);
            cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, fov, 1f - Mathf.Exp(-5f * dt));
        }
    }
}
