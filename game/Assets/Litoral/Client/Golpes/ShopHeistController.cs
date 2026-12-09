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
    /// panel de alarma, puertas y muebles que se abren, empleados con las manos arriba, clientes al piso o corriendo.
    /// Cuando el golpe se denuncia queda una marca para la policía (los policías son personas: F3). Las reglas las decide la simulación; esto solo dibuja y lee el teclado
    /// (E = primera acción del menú, F = segunda).
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class ShopHeistController : MonoBehaviour
    {

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private HeistSettings settings;
        [SerializeField] private MovementSettings movementSettings;
        [SerializeField] private ShopSite site;
        [SerializeField] private FameController fame;
        [SerializeField] private Litoral.Client.Barrio.PassMonitor monitor;

        [Header("Personajes")]
        [SerializeField] private HandsUpPose[] employeeHands;
        [SerializeField] private NpcCharacter[] customers;
        [SerializeField] private HandsUpPose[] customerHands;

        [Header("Local")]
        [SerializeField] private Renderer panelLamp;
        [SerializeField] private Light panelLight;
        [SerializeField] private FixtureView serviceDoor;
        [SerializeField] private AudioSource alarmSource;
        [SerializeField] private AudioSource clickSource;
        [SerializeField] private AudioSource crashSource;
        [Tooltip("Vidrio que se rompe (grabado); si no hay, usa el golpe generado")]
        [SerializeField] private AudioClip[] glassClips = new AudioClip[0];

        private HeistTuning tuning;
        private ShopLayout layout;
        private HeistState state;
        private MaterialPropertyBlock lampBlock;
        private Vector3[] fixtureAnchors;
        private bool bonusThisTick;
        private int nextSeed;

        public HeistState State => state;

        /// <summary>Demo grabada: el golpe queda denunciado (como si un vecino hubiera avisado).</summary>
        public void DemoDenounce()
        {
            state.Started = true;
            state.Police = PoliceState.Dispatched;
            OnEvent(HeistEvent.PoliceDispatched);
        }

        /// <summary>Se alejó del local con algo encima: falta cruzar el Paso o vender para que el golpe cuente.</summary>
        public bool EscapePending { get; private set; }

        /// <summary>Cruzó el Paso con vida o vendió lo robado: el golpe cuenta y suma fama.</summary>
        public void ConfirmEscape(bool sold)
        {
            if (!EscapePending) return;
            EscapePending = false;
            fame.Escaped();
            Say("¡GOLPE CUMPLIDO!", sold ? "Le vendiste lo robado al reducidor: el golpe cuenta y suma fama."
                : "Cruzaste el Paso con vida: el golpe cuenta y suma fama.", true);
        }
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

        private readonly Litoral.Client.Interface.MenuCursor cursor = new Litoral.Client.Interface.MenuCursor();

        /// <summary>La opción elegida del menú junto al objeto (la rueda la mueve, la E la usa; GDD §17).</summary>
        public int Selected => HeldOverride ?? cursor.Index;

        private void Awake()
        {
            tuning = settings.ToTuning();
            Bag = new Backpack(settings.BackpackWidth, settings.BackpackHeight);
            layout = site.ToLayout(settings);
            foreach (NpcCharacter customer in customers) customer.Setup(runner, movementSettings.ToTuning());
            lampBlock = new MaterialPropertyBlock();
            alarmSource.clip = ProceduralSounds.Alarm();
            clickSource.clip = ProceduralSounds.Click();
            crashSource.clip = ProceduralSounds.Crash();
            nextSeed = int.TryParse(CommandLine.Get("-semilla"), out int seed) ? seed : System.Environment.TickCount;
            fixtureAnchors = new Vector3[site.Fixtures.Count];
            for (int i = 0; i < fixtureAnchors.Length; i++) fixtureAnchors[i] = CenterOf(site.Fixtures[i]);
            OpenShop();
        }

        private void OnEnable()
        {
            runner.Ticked += OnTick;
            if (monitor != null) monitor.Crossed += OnCrossed;
        }

        private void OnDisable()
        {
            runner.Ticked -= OnTick;
            if (monitor != null) monitor.Crossed -= OnCrossed;
        }

        private void OnCrossed(Litoral.Simulation.World.PassCrossingKind kind, string pass)
        {
            if (kind == Litoral.Simulation.World.PassCrossingKind.LeftCity) ConfirmEscape(false);
        }

        /// <summary>El local abre (al empezar y después de cada golpe): todo cerrado y en su lugar.</summary>
        private void OpenShop(HeistState given = null)
        {
            state = given ?? new HeistState(layout, nextSeed++);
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

        /// <summary>La opción del menú que se mantiene ahora (E o la demo), o -1. En red viaja en cada comando.</summary>
        public int CurrentHeld
        {
            get
            {
                if (HeldOverride.HasValue) return HeldOverride.Value;
                if (keyboard.Active && !keyboard.Frozen && Input.GetKey(Litoral.Client.Interface.MenuCursor.UseKey)) return cursor.Index;
                return -1;
            }
        }

        // ------------------------------------------------------------------ en red (F2 parte C)

        /// <summary>En una partida en red el golpe lo corre el servidor: acá solo se copia y se muestra.</summary>
        public bool NetMirror { get; set; }

        /// <summary>El golpe es de este jugador (sin red, siempre; en red, si el servidor le dio el local).</summary>
        public bool Mine => !NetMirror || netMine;

        private bool netMine;

        private byte netGeneration;
        private bool eventsMine = true;
        private float netCloseUntil = -1f;
        private readonly System.Collections.Generic.List<HeistEvent> netEvents = new System.Collections.Generic.List<HeistEvent>();

        /// <summary>
        /// En el servidor: la escena muestra el golpe que corre ahí (puertas, muebles y gente), así los choques del servidor
        /// siguen al golpe (la puerta de servicio abierta deja pasar). No corre reglas ni muestra carteles.
        /// </summary>
        public void ShowServer(HeistState serverState)
        {
            NetMirror = true;
            if (serverState != state) OpenShop(serverState);
        }

        /// <summary>Se cerró la ventana del mueble: medio segundo sin volver a abrirla (hasta que el servidor confirme).</summary>
        public void NetClosed() => netCloseUntil = Time.time + 0.5f;

        /// <summary>Llegó el golpe del servidor. <paramref name="mine"/>: este jugador es el que roba (trae lo privado).</summary>
        public void ApplyNet(LiteNetLib.Utils.NetDataReader reader, byte generation, bool mine)
        {
            if (generation != netGeneration)
            {
                netGeneration = generation;
                OpenShop();
            }
            Litoral.Net.HeistCodec.ReadShared(reader, state);
            GridInventory bag = Litoral.Net.HeistCodec.ReadGrid(reader);
            if (bag != null && !Litoral.Net.HeistCodec.Same(Bag.Grid, bag)) Bag.Restore(bag);
            if (mine) Litoral.Net.HeistCodec.ReadPrivate(reader, state, Bag.Grid);
            else Litoral.Net.HeistCodec.ClearPrivate(state);
            if (Time.time < netCloseUntil && state.BrowsingFixture >= 0)
            {
                state.BrowsingFixture = -1;
                state.Taking.Clear();
            }
            Litoral.Net.HeistCodec.ReadEvents(reader, netEvents);
            netMine = mine;
            eventsMine = mine;
            bonusThisTick = false;
            foreach (HeistEvent e in netEvents) OnEvent(e);
            eventsMine = true;
        }

        /// <summary>Lo que se oye desde afuera cuando roba otro (sin carteles: esos son para el que roba).</summary>
        private void PublicSound(HeistEvent e)
        {
            switch (e)
            {
                case HeistEvent.PanelSmashed:
                case HeistEvent.DoorForced:
                case HeistEvent.RegisterBroken:
                    crashSource.Play();
                    break;
                case HeistEvent.CaseSmashed:
                    if (glassClips.Length > 0) crashSource.PlayOneShot(glassClips[UnityEngine.Random.Range(0, glassClips.Length)], 0.8f);
                    else crashSource.Play();
                    break;
                case HeistEvent.AlarmRinging:
                    alarmSource.Play();
                    break;
            }
        }

        private void OnTick(float deltaTime)
        {
            if (NetMirror)
            {
                foreach (NpcCharacter customer in customers) customer.BeforeTick();
                for (int i = 0; i < customers.Length; i++) customers[i].AfterTick(state.Customers[i].Body);
                return;
            }
            int held = CurrentHeld;
            bool isRobber = roles.Role != null && roles.Role.IsRobber;

            foreach (NpcCharacter customer in customers) customer.BeforeTick();

            HeistSystem.Tick(state, player.State, isRobber, new HeistInput
            {
                HeldOption = held,
                ExtraLootChance = fame.ExtraLootChance,
            }, Bag, tuning, layout, deltaTime);

            bonusThisTick = false;
            foreach (HeistEvent e in state.Events) OnEvent(e);
            for (int i = 0; i < customers.Length; i++) customers[i].AfterTick(state.Customers[i].Body);
            if (state.ReadyToReopen) OpenShop();
        }

        private void OnEvent(HeistEvent e)
        {
            if (!eventsMine)
            {
                PublicSound(e);
                return;
            }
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
                    if (glassClips.Length > 0) crashSource.PlayOneShot(glassClips[UnityEngine.Random.Range(0, glassClips.Length)], 0.8f);
                    else crashSource.Play();
                    break;
                case HeistEvent.BonusLoot:
                    bonusThisTick = true;
                    break;
                case HeistEvent.LootTaken:
                    clickSource.Play();
                    LootContents loot = state.LastLoot;
                    HeistSpotKind kind = layout.Fixtures[state.LastLootFixture].Kind;
                    string opened = HeistHud.SpotName(kind).ToUpperInvariant() + (kind == HeistSpotKind.Cabinet ? " ABIERTO" : " ABIERTA");
                    if (bonusThisTick)
                    {
                        Say("¡ALGO MÁS! (POR TU FAMA)", $"Además encontraste: {state.LastBonus.ToLowerInvariant()}. Pasalo a la mochila.", true);
                        break;
                    }
                    Say(opened, loot.Items.Count == 0 && loot.Cash == 0
                        ? DescribeLoot(loot)
                        : null, true); // cómo se pasan las cosas ya lo dice la ventana del mueble
                    break;
                case HeistEvent.CashTaken:
                    clickSource.Play();
                    Say("+ " + Money(state.LastCash), "Efectivo a la mochila: cada casilla junta hasta $ 25.000.", true);
                    break;
                case HeistEvent.PoliceDispatched:
                    Say("GOLPE DENUNCIADO", "Quedó marcado en el mapa de la policía: si hay policías de turno, van a venir.", false);
                    break;
                case HeistEvent.PoliceArrived:
                    Say("¡LLEGÓ LA POLICÍA!", "Alejate del local sin que te alcance.", false);
                    break;
                case HeistEvent.Escaped:
                    // GDD 3.0: alejarse del local no alcanza. El golpe cuenta (y suma fama) al cruzar el Paso
                    // con vida o al venderle lo robado al reducidor.
                    EscapePending = !Bag.IsEmpty;
                    Say("TE ALEJASTE DEL LOCAL", Bag.IsEmpty
                        ? "Te fuiste sin nada."
                        : $"Llevás encima {Money(Bag.TotalValue)}.", true); // qué hacer ahora lo dice el objetivo
                    break;
            }
        }

        private void Update()
        {
            HeistMenu menu = state != null ? state.Menu : null;
            if (menu != null && !menu.IsEmpty)
                cursor.Update((menu.Kind, menu.Index), menu.Options.Count,
                    locked: Input.GetKey(Litoral.Client.Interface.MenuCursor.UseKey) || Litoral.Client.Inventory.ModalUi.Open);
            else cursor.Reset();
            UpdatePeople();
            UpdateFixtures();
            UpdatePanelLamp();
        }

        /// <summary>La policía llegó al local. Con <paramref name="announce"/> en falso no muestra el cartel (ya lo están persiguiendo).</summary>
        public void PoliceArrived(bool announce = true)
        {
            if (!announce)
            {
                HeistSystem.PoliceArrived(state);
                state.Events.Remove(HeistEvent.PoliceArrived);
                return;
            }
            HeistSystem.PoliceArrived(state);
            foreach (HeistEvent e in state.Events) OnEvent(e);
        }

        /// <summary>Lo esposaron: pierde la mochila (y si había un golpe en curso, termina en arresto). Devuelve lo perdido.</summary>
        public int RobberArrested()
        {
            int lost = HeistSystem.RobberArrested(state, Bag, tuning);
            EscapePending = false;
            return lost;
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
        public static string Money(int amount) => Litoral.Client.Interface.HudKit.Money(amount);
    }
}
