using Litoral.Client.Characters;
using Litoral.Client.Fame;
using Litoral.Client.Robo;
using Litoral.Client.Roles;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// H2.3: corre las reglas de un golpe chico (<see cref="HeistSystem"/>) en cada tick y muestra el resultado:
    /// panel de alarma, puertas y muebles que se abren, empleados con las manos arriba, clientes al piso o corriendo,
    /// policía que llega y persigue. Las reglas las decide la simulación; esto solo dibuja y lee el teclado
    /// (E = primera acción del menú, F = segunda).
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class ShopHeistController : MonoBehaviour
    {
        public static readonly KeyCode[] OptionKeys = { KeyCode.E, KeyCode.F, KeyCode.G };
        private const float ArrestHoldSeconds = 4f;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private HeistSettings settings;
        [SerializeField] private MovementSettings movementSettings;
        [SerializeField] private ShopSite site;
        [Tooltip("Dónde reaparece el ladrón arrestado (por ahora, en el Puente del lado del Cordón)")]
        [SerializeField] private Transform releasePoint;
        [SerializeField] private float releaseYaw = 270f;
        [SerializeField] private Barrio.PassMonitor monitor;
        [SerializeField] private FameController fame;

        [Header("Personajes")]
        [SerializeField] private NpcCharacter officer;
        [SerializeField] private CharacterController officerBody;
        [SerializeField] private HandsUpPose[] employeeHands;
        [SerializeField] private NpcCharacter[] customers;
        [SerializeField] private HandsUpPose[] customerHands;
        [SerializeField] private HandsUpPose playerHands;

        [Header("Local")]
        [SerializeField] private Renderer panelLamp;
        [SerializeField] private Light panelLight;
        [SerializeField] private FixtureView serviceDoor;
        [SerializeField] private AudioSource alarmSource;
        [SerializeField] private AudioSource sirenSource;
        [SerializeField] private AudioSource clickSource;
        [SerializeField] private AudioSource crashSource;

        private HeistTuning tuning;
        private ShopLayout layout;
        private MovementTuning officerTuning;
        private UnityCharacterCollision officerCollision;
        private HeistState state;
        private MaterialPropertyBlock lampBlock;
        private float arrestedAt = -1f;
        private Vector3[] fixtureAnchors;
        private bool bonusThisTick;
        private int nextSeed;

        public HeistState State => state;
        public HeistTuning Tuning => tuning;
        public ShopLayout Layout => layout;
        /// <summary>La mochila del jugador (plata sucia + grilla). Se pierde al ser arrestado.</summary>
        public Backpack Bag { get; private set; }
        public string ShopName => site.ShopName;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Si no es null, reemplaza al teclado (lo usa la demo grabada): qué acción del menú se mantiene.</summary>
        public int? HeldOverride { get; set; }

        private void Awake()
        {
            tuning = settings.ToTuning();
            Bag = new Backpack(settings.BackpackWidth, settings.BackpackHeight);
            layout = site.ToLayout(settings);
            officerTuning = movementSettings.ToTuning();
            officerTuning.SprintSpeed = settings.OfficerSprintSpeed;
            officerCollision = new UnityCharacterCollision(officerBody);
            officer.Setup(runner, officerTuning);
            foreach (NpcCharacter customer in customers) customer.Setup(runner, movementSettings.ToTuning());
            lampBlock = new MaterialPropertyBlock();
            alarmSource.clip = ProceduralSounds.Alarm();
            sirenSource.clip = ProceduralSounds.Siren();
            clickSource.clip = ProceduralSounds.Click();
            crashSource.clip = ProceduralSounds.Crash();
            nextSeed = int.TryParse(CommandLine.Get("-semilla"), out int seed) ? seed : System.Environment.TickCount;
            fixtureAnchors = new Vector3[site.Fixtures.Count];
            for (int i = 0; i < fixtureAnchors.Length; i++) fixtureAnchors[i] = CenterOf(site.Fixtures[i]);
            OpenShop();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        /// <summary>El local abre (al empezar y después de cada golpe): todo cerrado y en su lugar.</summary>
        private void OpenShop()
        {
            state = new HeistState(layout, nextSeed++);
            officer.gameObject.SetActive(false);
            officerBody.gameObject.SetActive(false);
            foreach (HandsUpPose hands in employeeHands) hands.Raised = false;
            for (int i = 0; i < customers.Length; i++)
            {
                customers[i].gameObject.SetActive(true);
                customerHands[i].Raised = false;
                customers[i].BeforeTick();
                customers[i].AfterTick(state.Customers[i].Body);
            }
            foreach (ShopSite.Fixture fixture in site.Fixtures)
            {
                if (fixture.View != null) fixture.View.ResetView();
            }
            serviceDoor.ResetView();
            alarmSource.Stop();
        }

        private void OnTick(float deltaTime)
        {
            int held = -1;
            if (HeldOverride.HasValue) held = HeldOverride.Value;
            else if (keyboard.Active && arrestedAt < 0f)
            {
                for (int i = 0; i < OptionKeys.Length; i++)
                {
                    if (Input.GetKey(OptionKeys[i]))
                    {
                        held = i;
                        break;
                    }
                }
            }
            bool isRobber = roles.Role != null && roles.Role.IsRobber;

            if (state.Officer != null) officer.BeforeTick();
            foreach (NpcCharacter customer in customers) customer.BeforeTick();

            HeistSystem.Tick(state, player.State, isRobber, new HeistInput
            {
                HeldOption = held,
                PoliceResponseFactor = fame.PoliceResponseFactor,
                ExtraLootChance = fame.ExtraLootChance,
            }, Bag, tuning, layout,
                officerTuning, officerCollision, deltaTime);

            bonusThisTick = false;
            foreach (HeistEvent e in state.Events) OnEvent(e);
            if (state.Officer != null) officer.AfterTick(state.Officer);
            for (int i = 0; i < customers.Length; i++) customers[i].AfterTick(state.Customers[i].Body);
            if (state.ReadyToReopen) OpenShop();
        }

        private void OnEvent(HeistEvent e)
        {
            switch (e)
            {
                case HeistEvent.HeistStarted:
                    Say("¡GOLPE EN CURSO!", "Apuntá a los empleados (clic derecho) antes de que aprieten el botón de pánico.", false);
                    break;
                case HeistEvent.PanelTampered:
                    clickSource.Play();
                    Say("ALARMA ANULADA", "Manipulaste el panel: no va a sonar.", true);
                    break;
                case HeistEvent.PanelSmashed:
                    crashSource.Play();
                    Say("PANEL ROTO", $"La alarma no suena, pero un vecino escuchó: avisa en {tuning.NeighborCallSeconds:0} s.", false);
                    break;
                case HeistEvent.NeighborCalled:
                    Say("UN VECINO LLAMÓ A LA POLICÍA", "Escuchó el golpe del panel.", false);
                    break;
                case HeistEvent.DoorForced:
                    crashSource.Play();
                    Say("PUERTA FORZADA", "Entraste a la fuerza por la puerta de servicio.", false);
                    break;
                case HeistEvent.DoorPicked:
                    clickSource.Play();
                    Say("PUERTA ABIERTA", "Ganzúa: entraste sin hacer ruido.", true);
                    break;
                case HeistEvent.DoorOpened:
                    clickSource.Play();
                    break;
                case HeistEvent.AlarmCountdownStarted:
                    Say("¡SALTÓ LA ALARMA!", $"Suena en {tuning.AlarmCountdownSeconds:0} s. Se puede anular en el panel de afuera.", false);
                    break;
                case HeistEvent.AlarmRinging:
                    alarmSource.Play();
                    Say("¡SUENA LA ALARMA!", "La policía ya está avisada.", false);
                    break;
                case HeistEvent.EmployeeHandsUp:
                    Say("MANOS ARRIBA", "El empleado levanta las manos y no avisa.", true);
                    break;
                case HeistEvent.EmployeeAlerted:
                    Say("¡BOTÓN DE PÁNICO!", "Un empleado avisó a la policía.", false);
                    break;
                case HeistEvent.CustomerFled:
                    Say("¡UN CLIENTE SALE CORRIENDO!", "Apuntale antes de que llegue a la calle o va a avisar.", false);
                    break;
                case HeistEvent.CustomerStopped:
                    Say("¡AL PISO!", "El cliente se tiró al piso.", true);
                    break;
                case HeistEvent.CustomerEscaped:
                    Say("EL CLIENTE SE ESCAPÓ", "Ya llamó a la policía.", false);
                    break;
                case HeistEvent.KeyObtained:
                    clickSource.Play();
                    Say("TENÉS LA LLAVE", "El encargado te dio la llave de la caja fuerte.", true);
                    break;
                case HeistEvent.CaseSmashed:
                    crashSource.Play();
                    break;
                case HeistEvent.BonusLoot:
                    bonusThisTick = true;
                    break;
                case HeistEvent.LootTaken:
                    clickSource.Play();
                    LootContents loot = state.LastLoot;
                    string opened = HeistHud.SpotName(layout.Fixtures[state.LastLootFixture].Kind).ToUpperInvariant() + " ABIERTA";
                    if (bonusThisTick)
                    {
                        Say("¡ALGO MÁS! (POR TU FAMA)", $"Además encontraste: {state.LastBonus.ToLowerInvariant()}. Pasalo a la mochila.", true);
                        break;
                    }
                    if (loot.Items.Count == 0) Say(loot.Cash > 0 ? "+ " + Money(loot.Cash) : opened, DescribeLoot(loot), true);
                    else Say(loot.Cash > 0 ? "+ " + Money(loot.Cash) + " EN EFECTIVO" : opened,
                        "Pasá a la mochila lo que te sirva (arrastrá, o clic derecho).", true);
                    break;
                case HeistEvent.PoliceDispatched:
                    Say("GOLPE DENUNCIADO", $"El patrullero llega en {state.PoliceEta:0} s.", false);
                    break;
                case HeistEvent.PoliceArrived:
                    officerBody.gameObject.SetActive(true);
                    officerCollision.Teleport(layout.PoliceSpawn.ToUnity());
                    officer.gameObject.SetActive(true);
                    Say("¡LLEGÓ LA POLICÍA!", "Alejate del local sin que te alcance.", false);
                    break;
                case HeistEvent.Escaped:
                    if (!Bag.IsEmpty) fame.Escaped();
                    Say("¡TE ESCAPASTE!", Bag.IsEmpty
                        ? "Te fuiste sin nada."
                        : $"Llevás encima {Money(Bag.TotalValue)}. Los objetos se venden al reducidor.", true);
                    break;
                case HeistEvent.Arrested:
                    arrestedAt = Time.time;
                    fame.Arrested();
                    keyboard.Frozen = true;
                    playerHands.Raised = true;
                    Say("¡TE ESPOSARON!", state.LostValue > 0
                        ? $"Perdiste todo lo que llevabas encima: {Money(state.LostValue)}."
                        : "No llevabas nada encima.", false);
                    break;
            }
        }

        private void Update()
        {
            UpdatePeople();
            UpdateFixtures();
            UpdatePanelLamp();
            UpdateSounds();
            if (arrestedAt >= 0f && Time.time - arrestedAt >= ArrestHoldSeconds) Release();
        }

        /// <summary>Por ahora el arrestado reaparece en el Puente, del lado del Cordón (el parte y el refugio llegan en H2.7).</summary>
        private void Release()
        {
            arrestedAt = -1f;
            playerHands.Raised = false;
            keyboard.Frozen = false;
            player.Teleport(releasePoint.position, releaseYaw);
            monitor.Teleport(releasePoint.position);
            Say("QUEDASTE LIBRE", "Por ahora reaparecés en el Puente, del lado del Cordón: sin mochila y ya no sos ladrón.", false);
        }

        private void UpdatePeople()
        {
            for (int i = 0; i < employeeHands.Length && i < state.Employees.Length; i++)
            {
                employeeHands[i].Raised = state.Employees[i].State == EmployeeState.HandsUp;
            }
            for (int i = 0; i < customers.Length; i++)
            {
                CustomerState customer = state.Customers[i].State;
                customerHands[i].Raised = customer == CustomerState.Down;
                bool visible = customer != CustomerState.Gone;
                if (customers[i].gameObject.activeSelf != visible) customers[i].gameObject.SetActive(visible);
            }
        }

        private void UpdateFixtures()
        {
            for (int i = 0; i < site.Fixtures.Count; i++)
            {
                FixtureView view = site.Fixtures[i].View;
                if (view == null) continue;
                FixtureRuntime runtime = state.Fixtures[i];
                bool working = state.Active != null && state.ActiveIndex == i && state.ActiveKind == site.Fixtures[i].Kind;
                view.Openness = runtime.Opened ? 1f : working ? state.Active.Progress * 0.15f : 0f;
                view.Emptied = runtime.Opened;
                view.Smashed = runtime.Smashed;
            }
            bool doorWorking = state.Active != null &&
                (state.ActiveKind == HeistSpotKind.ServiceDoorOutside || state.ActiveKind == HeistSpotKind.ServiceDoorInside);
            serviceDoor.Openness = state.ServiceDoor == DoorState.Open ? 1f : doorWorking ? state.Active.Progress * 0.05f : 0f;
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
            bool sirenOn = state.Outcome == HeistOutcome.InProgress &&
                ((state.Police == PoliceState.Dispatched && state.PoliceEta < 8f) || state.Police == PoliceState.OnScene);
            if (sirenOn && !sirenSource.isPlaying) sirenSource.Play();
            if (!sirenOn && sirenSource.isPlaying) sirenSource.Stop();
            sirenSource.transform.position = state.Officer != null
                ? officer.transform.position + Vector3.up * 1.5f
                : layout.PoliceSpawn.ToUnity();
        }

        /// <summary>Dónde dibujar el menú: junto al objeto (no donde se para el ladrón).</summary>
        public Vector3 MenuAnchor(HeistMenu menu)
        {
            switch (menu.Kind)
            {
                case HeistSpotKind.AlarmPanel: return panelLamp.transform.position;
                case HeistSpotKind.ServiceDoorOutside:
                case HeistSpotKind.ServiceDoorInside: return serviceDoor.transform.position + Vector3.up * 1.3f;
                case HeistSpotKind.Employee: return site.Employees[menu.Index].Spot.position + Vector3.up * 1.4f;
                default:
                    return menu.Index >= 0 && menu.Index < fixtureAnchors.Length
                        ? fixtureAnchors[menu.Index]
                        : menu.Anchor.ToUnity() + Vector3.up;
            }
        }

        private static Vector3 CenterOf(ShopSite.Fixture fixture)
        {
            if (fixture.View == null) return fixture.Stand.position + Vector3.up;
            Transform unit = fixture.View.transform.parent;
            Renderer[] renderers = unit.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return unit.position + Vector3.up;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds.center + Vector3.up * bounds.extents.y * 0.5f;
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        public static string DescribeLoot(LootContents loot)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (loot.Cash > 0) parts.Add("efectivo " + Money(loot.Cash));
            foreach (LootItem item in loot.Items) parts.Add(item.Name.ToLowerInvariant());
            return parts.Count == 0 ? "Estaba vacío." : char.ToUpperInvariant(parts[0][0]) + parts[0].Substring(1)
                + (parts.Count > 1 ? ", " + string.Join(", ", parts.GetRange(1, parts.Count - 1)) : "") + ".";
        }

        /// <summary>Plata con punto de miles: $ 18.500.</summary>
        public static string Money(int amount) => RobberyController.Money(amount);
    }
}
