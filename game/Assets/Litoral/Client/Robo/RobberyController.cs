using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Litoral.Client.Robo
{
    /// <summary>
    /// Prueba H1.3: corre las reglas del golpe (<see cref="RobberySystem"/>) en cada tick y muestra
    /// el resultado: luz y timbre del panel, empleado con las manos arriba, cajón de la caja,
    /// policía que llega con sirena y persigue. Las reglas las decide la simulación; esto solo dibuja.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class RobberyController : MonoBehaviour
    {
        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private RobberySettings settings;
        [SerializeField] private MovementSettings movementSettings;
        [SerializeField] private KioskSite site;

        [Header("Personajes")]
        [SerializeField] private NpcCharacter officer;
        [SerializeField] private CharacterController officerBody;
        [SerializeField] private HandsUpPose employeeHands;
        [SerializeField] private HandsUpPose playerHands;

        [Header("Local")]
        [SerializeField] private Renderer panelLamp;
        [SerializeField] private Light panelLight;
        [SerializeField] private Transform registerDrawer;
        [SerializeField] private AudioSource alarmSource;
        [SerializeField] private AudioSource sirenSource;
        [SerializeField] private AudioSource clickSource;

        private RobberyTuning tuning;
        private KioskLayout layout;
        private MovementTuning officerTuning;
        private UnityCharacterCollision officerCollision;
        private RobberyState state;
        private Vector3 drawerClosed;
        private MaterialPropertyBlock lampBlock;
        private bool outcomeShown;

        public RobberyState State => state;
        public RobberyTuning Tuning => tuning;

        /// <summary>Avisos para la pantalla (texto, y si es bueno o malo para el ladrón).</summary>
        public event System.Action<string, bool> Notice;

        /// <summary>Si no es null, reemplaza a la tecla E (lo usa la demo grabada).</summary>
        public bool? InteractOverride { get; set; }

        private void Awake()
        {
            tuning = settings.ToTuning();
            layout = site.ToLayout();
            officerTuning = movementSettings.ToTuning();
            officerTuning.SprintSpeed = settings.OfficerSprintSpeed;
            officerCollision = new UnityCharacterCollision(officerBody);
            state = new RobberyState(tuning);
            officer.Setup(runner, officerTuning);
            officer.gameObject.SetActive(false);
            officerBody.gameObject.SetActive(false);
            drawerClosed = registerDrawer.localPosition;
            lampBlock = new MaterialPropertyBlock();
            alarmSource.clip = ProceduralSounds.Alarm();
            sirenSource.clip = ProceduralSounds.Siren();
            clickSource.clip = ProceduralSounds.Click();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void OnTick(float deltaTime)
        {
            bool interact = InteractOverride ?? (keyboard.Active && Input.GetKey(KeyCode.E));
            if (state.Officer != null) officer.BeforeTick();

            RobberySystem.Tick(state, player.State, new RobberyInput { InteractHeld = interact }, tuning, layout,
                officerTuning, officerCollision, deltaTime);

            foreach (RobberyEvent e in state.Events) OnEvent(e);
            if (state.Officer != null) officer.AfterTick(state.Officer);
        }

        private void OnEvent(RobberyEvent e)
        {
            switch (e)
            {
                case RobberyEvent.PanelTampered:
                    clickSource.Play();
                    Notice?.Invoke("Panel manipulado: la alarma no va a sonar", true);
                    break;
                case RobberyEvent.AlarmCountdownStarted:
                    Notice?.Invoke($"¡Entraste a la fuerza! La alarma suena en {tuning.AlarmCountdownSeconds:0} s", false);
                    break;
                case RobberyEvent.AlarmRinging:
                    alarmSource.Play();
                    Notice?.Invoke("¡Suena la alarma!", false);
                    break;
                case RobberyEvent.EmployeeHandsUp:
                    employeeHands.Raised = true;
                    Notice?.Invoke("El empleado levanta las manos", true);
                    break;
                case RobberyEvent.EmployeeAlerted:
                    Notice?.Invoke("¡El empleado apretó el botón de pánico!", false);
                    break;
                case RobberyEvent.RegisterOpened:
                    clickSource.Play();
                    Notice?.Invoke($"Caja abierta: +{Money(tuning.RegisterCash)}", true);
                    break;
                case RobberyEvent.PoliceDispatched:
                    Notice?.Invoke($"Golpe en curso: la policía llega en {tuning.PoliceResponseSeconds:0} s", false);
                    break;
                case RobberyEvent.PoliceArrived:
                    officerBody.gameObject.SetActive(true);
                    officerCollision.Teleport(layout.PoliceSpawn.ToUnity());
                    officer.gameObject.SetActive(true);
                    Notice?.Invoke("¡Llegó la policía!", false);
                    break;
                case RobberyEvent.Arrested:
                    Notice?.Invoke("¡Rendite! Te esposaron", false);
                    break;
                case RobberyEvent.Escaped:
                    Notice?.Invoke($"¡Te escapaste con {Money(state.Loot)}!", true);
                    break;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

            if (state.Outcome != RobberyOutcome.InProgress && !outcomeShown)
            {
                outcomeShown = true;
                if (state.Officer != null) state.Officer.Velocity = Vec3.Zero;
                if (state.Outcome == RobberyOutcome.Arrested)
                {
                    keyboard.Active = false;
                    playerHands.Raised = true;
                }
            }

            UpdatePanelLamp();
            UpdateSounds();
            float open = state.Register.Done ? 1f : state.Register.Progress * 0.15f;
            registerDrawer.localPosition = Vector3.Lerp(registerDrawer.localPosition,
                drawerClosed + registerDrawer.parent.InverseTransformVector(registerDrawer.forward) * 0.28f * open,
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        private void UpdatePanelLamp()
        {
            Color color;
            float blink = 1f;
            switch (state.Alarm)
            {
                case AlarmState.Armed:
                    color = new Color(0.1f, 1f, 0.2f);
                    break;
                case AlarmState.Countdown:
                    color = new Color(1f, 0.6f, 0.05f);
                    blink = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f ? 1f : 0.1f;
                    break;
                case AlarmState.Ringing:
                    color = new Color(1f, 0.05f, 0.03f);
                    blink = Mathf.Repeat(Time.time * 5f, 1f) < 0.5f ? 1f : 0.05f;
                    break;
                default:
                    color = new Color(0.05f, 0.05f, 0.05f);
                    blink = 0f;
                    break;
            }
            panelLamp.GetPropertyBlock(lampBlock);
            lampBlock.SetColor("_BaseColor", color * Mathf.Max(blink, 0.15f));
            lampBlock.SetColor("_EmissionColor", color * (4f * blink));
            panelLamp.SetPropertyBlock(lampBlock);
            panelLight.color = color;
            panelLight.intensity = (state.Alarm == AlarmState.Ringing ? 1f : 0.3f) * blink;
        }

        private void UpdateSounds()
        {
            bool sirenOn = state.Outcome == RobberyOutcome.InProgress &&
                ((state.Police == PoliceState.Dispatched && state.PoliceEta < 8f) || state.Police == PoliceState.OnScene);
            if (sirenOn && !sirenSource.isPlaying) sirenSource.Play();
            if (!sirenOn && sirenSource.isPlaying) sirenSource.Stop();
            Transform siren = sirenSource.transform;
            siren.position = state.Officer != null ? officer.transform.position + Vector3.up * 1.5f : layout.PoliceSpawn.ToUnity();
        }

        /// <summary>Plata con punto de miles: $ 18.500.</summary>
        public static string Money(int amount) =>
            "$ " + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", ".");
    }
}
