using UnityEngine;

namespace Litoral.Client.Player
{
    /// <summary>
    /// Animación por código de un muñeco hecho con formas simples (sin esqueleto):
    /// balanceo de piernas y brazos según la velocidad, agachado y salto.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        [SerializeField] private Transform hips;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private float legLength = 0.88f;
        [SerializeField] private float strideMeters = 1.4f;
        [SerializeField] private float crouchLegAngle = 55f;

        private float phase;
        private float crouchBlend;
        private float airBlend;

        public void Configure(Transform hipsPivot, Transform torsoPivot, Transform leftArmPivot, Transform rightArmPivot,
            Transform leftLegPivot, Transform rightLegPivot, float legLengthMeters)
        {
            hips = hipsPivot;
            torso = torsoPivot;
            leftArm = leftArmPivot;
            rightArm = rightArmPivot;
            leftLeg = leftLegPivot;
            rightLeg = rightLegPivot;
            legLength = legLengthMeters;
        }

        public void UpdatePose(float speed, bool running, bool crouching, bool grounded, float dt)
        {
            phase += dt * speed / strideMeters * Mathf.PI;
            crouchBlend = Mathf.MoveTowards(crouchBlend, crouching ? 1f : 0f, dt * 5f);
            airBlend = Mathf.MoveTowards(airBlend, grounded ? 0f : 1f, dt * 6f);

            float amplitude = Mathf.Lerp(0f, running ? 50f : 30f, Mathf.Clamp01(speed / 2f)) * (1f - airBlend);
            float swing = Mathf.Sin(phase) * amplitude;

            // Agachado: piernas hacia adelante y cadera más baja; en el aire, piernas recogidas.
            float legBase = -crouchLegAngle * crouchBlend;
            leftLeg.localRotation = Quaternion.Euler(legBase + swing * (1f - crouchBlend * 0.5f) - 25f * airBlend, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(legBase - swing * (1f - crouchBlend * 0.5f) + 10f * airBlend, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.8f - 30f * airBlend, 0f, -6f);
            rightArm.localRotation = Quaternion.Euler(swing * 0.8f - 30f * airBlend, 0f, 6f);

            float hipHeight = legLength * Mathf.Cos(crouchLegAngle * crouchBlend * Mathf.Deg2Rad);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.04f * Mathf.Clamp01(amplitude / 40f);
            hips.localPosition = new Vector3(0f, hipHeight + bob, 0f);
            torso.localRotation = Quaternion.Euler(25f * crouchBlend + (running ? 10f : 0f) * (1f - crouchBlend), 0f, 0f);
        }
    }
}
