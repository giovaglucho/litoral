using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Pasos y aterrizaje del jugador (MB.3), con sonidos grabados (Kenney, CC0). Un paso cada tantos metros
    /// según cómo anda, bajito y con variación de tono para que no se note la repetición; agachado casi no suena.
    /// El aterrizaje suena más fuerte cuanto más rápido caía.
    /// </summary>
    public sealed class Footsteps : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter character;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] steps = new AudioClip[0];
        [SerializeField] private AudioClip[] landings = new AudioClip[0];

        [Header("Metros entre paso y paso")]
        [SerializeField] private float walkStride = 0.75f;
        [SerializeField] private float jogStride = 1.35f;
        [SerializeField] private float sprintStride = 1.9f;
        [SerializeField] private float crouchStride = 1.0f;

        [Header("Volumen")]
        [SerializeField] private float walkVolume = 0.16f;
        [SerializeField] private float jogVolume = 0.24f;
        [SerializeField] private float sprintVolume = 0.32f;
        [SerializeField] private float crouchVolume = 0.07f;
        [Tooltip("Volumen del aterrizaje desde una caída de 7 m/s o más")]
        [SerializeField] private float landingVolume = 0.5f;

        private float travelled;
        private int lastLandings;
        private int lastStep = -1;
        private Vector3 lastPosition;
        private bool hasPosition;

        private void Start()
        {
            if (character != null) lastLandings = character.Landings;
        }

        private void Update()
        {
            if (character == null || source == null || character.State == null) return;
            CharacterState state = character.State;
            Vector3 position = character.transform.position;
            if (!hasPosition)
            {
                lastPosition = position;
                hasPosition = true;
            }

            if (character.Landings != lastLandings)
            {
                lastLandings = character.Landings;
                Land(character.LastLandingSpeed);
                travelled = 0f;
            }

            Vector3 moved = position - lastPosition;
            lastPosition = position;
            moved.y = 0f;
            // Un salto grande de posición es un teletransporte, no un paso.
            if (moved.sqrMagnitude > 4f || character.Flying || !state.Grounded || state.Gait == Gait.Still)
            {
                if (state.Gait == Gait.Still) travelled = Mathf.Min(travelled, 0f);
                return;
            }

            travelled += moved.magnitude;
            float stride = Stride(state.Gait);
            if (travelled < stride) return;
            travelled -= stride;
            Play(steps, Volume(state.Gait));
        }

        private void Land(float fallSpeed)
        {
            float strength = Mathf.Clamp01(fallSpeed / 7f);
            Play(landings, landingVolume * Mathf.Lerp(0.35f, 1f, strength));
            Play(steps, jogVolume);
        }

        private float Stride(Gait gait)
        {
            switch (gait)
            {
                case Gait.Sprint: return sprintStride;
                case Gait.Jog: return jogStride;
                case Gait.Crouch: return crouchStride;
                default: return walkStride;
            }
        }

        private float Volume(Gait gait)
        {
            switch (gait)
            {
                case Gait.Sprint: return sprintVolume;
                case Gait.Jog: return jogVolume;
                case Gait.Crouch: return crouchVolume;
                default: return walkVolume;
            }
        }

        private void Play(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            int index = Random.Range(0, clips.Length);
            if (clips.Length > 1 && index == lastStep) index = (index + 1) % clips.Length;
            lastStep = index;
            source.pitch = Random.Range(0.93f, 1.07f);
            source.PlayOneShot(clips[index], volume * Random.Range(0.85f, 1f));
        }
    }
}
