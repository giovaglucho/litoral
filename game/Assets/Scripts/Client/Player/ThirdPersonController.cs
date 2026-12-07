using Litoral.Simulation.Movement;
using UnityEngine;

namespace Litoral.Client.Player
{
    /// <summary>
    /// Lee el teclado, se lo pasa al <see cref="CharacterMotor"/> (reglas en la simulación)
    /// y aplica la velocidad con el CharacterController de Unity (colisiones).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [SerializeField] private MovementSettings settings;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private CharacterRig rig;
        [SerializeField] private float turnDegreesPerSecond = 720f;
        [SerializeField] private float heightChangePerSecond = 5f;
        [SerializeField] private float respawnBelowY = -15f;

        private CharacterController controller;
        private CharacterMotor motor;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;

        public CharacterMotor Motor => motor;
        public float CurrentHeight => controller != null ? controller.height : settings.StandingHeight;
        public bool IsGrounded => controller != null && controller.isGrounded;

        public void Configure(MovementSettings movementSettings, Transform cameraTransformToFollow, CharacterRig characterRig)
        {
            settings = movementSettings;
            cameraTransform = cameraTransformToFollow;
            rig = characterRig;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            motor = new CharacterMotor(settings.ToTuning());
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 forward = Flat(cameraTransform.forward);
            Vector3 right = Flat(cameraTransform.right);
            Vector3 move = forward * Input.GetAxisRaw("Vertical") + right * Input.GetAxisRaw("Horizontal");

            var input = new MovementInput(
                move.x, move.z,
                run: Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                jump: Input.GetKeyDown(KeyCode.Space),
                crouch: Input.GetKey(KeyCode.C));

            motor.Step(input, controller.isGrounded, CanStand(), dt);
            ApplyHeight(motor.Height, dt);
            controller.Move(new Vector3(motor.VelocityX, motor.VelocityY, motor.VelocityZ) * dt);

            var horizontal = new Vector3(motor.VelocityX, 0f, motor.VelocityZ);
            if (horizontal.sqrMagnitude > 0.04f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(horizontal), turnDegreesPerSecond * dt);
            }

            if (rig != null)
            {
                rig.UpdatePose(motor.HorizontalSpeed, motor.IsRunning, motor.Stance == Stance.Crouching, controller.isGrounded, dt);
            }

            if (transform.position.y < respawnBelowY) Respawn();
        }

        private bool CanStand()
        {
            if (motor.Stance == Stance.Standing) return true;
            float radius = controller.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (radius + 0.05f);
            Vector3 top = transform.position + Vector3.up * (settings.StandingHeight - radius);
            return !Physics.CheckCapsule(bottom, top, radius, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight(float target, float dt)
        {
            float height = Mathf.MoveTowards(controller.height, target, heightChangePerSecond * dt);
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void Respawn()
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            motor = new CharacterMotor(settings.ToTuning());
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero;
        }
    }
}
