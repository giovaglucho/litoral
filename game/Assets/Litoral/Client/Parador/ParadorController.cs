using System;
using Litoral.Client.Banking;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using Litoral.Simulation.World;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// H3.2: el Parador, refugio común sobre la ruta del Cordón. Zona segura (sin roles ni policía), donde se arranca y se
    /// reaparece. Cacho, en la barra, lava el efectivo al instante (se queda una comisión, el resto va a la cuenta del banco)
    /// y guarda plata en su escondite. Para ir y volver: desde la punta del Puente (del lado del Cordón) o desde la ruta,
    /// "¿A dónde vas?" y una carga corta. Las reglas están en <see cref="ParadorSystem"/> y <see cref="TravelSystem"/>.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class ParadorController : MonoBehaviour
    {
        /// <summary>La E: usa la opción elegida con la rueda (GDD §17) y confirma en las ventanas.</summary>
        public const KeyCode UseKey = Litoral.Client.Interface.MenuCursor.UseKey;

        /// <summary>Las opciones del menú de Cacho, en orden.</summary>
        public static readonly Window[] CachoOptions = { Window.Talk, Window.Launder, Window.Stash };

        private readonly Litoral.Client.Interface.MenuCursor cursor = new Litoral.Client.Interface.MenuCursor();

        /// <summary>La opción elegida del menú de Cacho.</summary>
        public int Selected => cursor.Index;

        /// <summary>Elige una opción del menú de Cacho (las demos, para que se vea en el video).</summary>
        public void Select(Window window) => cursor.Set(System.Array.IndexOf(CachoOptions, window));

        public enum Window { None, Launder, Stash, Talk }

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private BankController bank;
        [SerializeField] private CustodyController custody;
        [SerializeField] private ParadorSettings settings;
        [Header("Marcas del modelo (tools/blender/parador_modelo.py)")]
        [SerializeField] private Transform origin;
        [SerializeField] private Transform arrival;
        [SerializeField] private Transform exitMin;
        [SerializeField] private Transform exitMax;
        [SerializeField] private Transform zoneMin;
        [SerializeField] private Transform zoneMax;
        [Tooltip("Dónde se para el que le habla a Cacho (frente a la barra)")]
        [SerializeField] private Transform counter;
        [SerializeField] private Transform respawn;
        [Header("La Ciudad")]
        [Tooltip("La punta del Puente del lado del Cordón (donde se ofrece viajar al Parador)")]
        [SerializeField] private Transform passPoint;
        [Tooltip("Dónde se llega al volver a la Ciudad (sobre el Puente, del lado del Cordón, mirando a la Ciudad)")]
        [SerializeField] private Transform cityArrival;
        [SerializeField] private AudioSource clickSource;
        [Header("Parte B: la computadora y la ruleta (sus ventanas también sueltan el mouse)")]
        [SerializeField] private MarketController market;
        [SerializeField] private RouletteController roulette;
        [SerializeField] private Litoral.Client.Missions.MissionController mission;

        private ParadorTuning tuning;
        private bool passOfferSuppressed;
        private bool maskWarned;

        public ParadorTuning Tuning => tuning;
        public CashStash Stash { get; private set; }
        public TravelState Travel { get; } = new TravelState();
        public Window Open { get; private set; }
        /// <summary>Monto elegido en la ventana abierta.</summary>
        public int Amount { get; private set; }
        public int AmountStep => Mathf.Max(1, settings.AmountStep);
        /// <summary>Lo que pasó con la última operación (se muestra en la ventana: con la ventana abierta no salen carteles).</summary>
        public string Feedback { get; private set; }
        public bool FeedbackGood { get; private set; }

        public Backpack Bag => heist.Bag;
        public Litoral.Simulation.Banking.BankState BankState => bank.State;
        public Vector3 OriginPosition => origin.position;
        public Vector3 CachoPosition => counter.position;
        public Vector3 ExitCenter => (exitMin.position + exitMax.position) / 2f;
        public Vector3 RespawnPosition => respawn.position;
        public Vector3 ArrivalPosition => arrival.position;
        public Vector3 CityArrivalPosition => cityArrival.position;
        /// <summary>Punta del Puente, del lado de afuera: ahí se ofrece el viaje al Parador.</summary>
        public Vector3 PassPosition => passPoint.position;
        /// <summary>Hacia la Ciudad, desde la llegada sobre el Puente.</summary>
        public Vector3 CityArrivalForward => cityArrival.forward;
        public float RespawnYaw => Heading(respawn.position, counter.position);

        /// <summary>Está en el Parador (el predio y su pedazo de ruta): zona segura.</summary>
        public bool InParador => Inside(player.transform.position, zoneMin.position, zoneMax.position);
        public bool NearCacho { get; private set; }
        /// <summary>Parado sobre la ruta, frente al arco: puede irse.</summary>
        public bool OnExit => Inside(player.transform.position, exitMin.position, exitMax.position);
        /// <summary>Se ofrece viajar ("¿A dónde vas?"): en la ruta del Parador o en la punta del Puente después de salir de la Ciudad.</summary>
        public bool OfferTravel => !Travel.Active && !AnyWindow && Free && (InParador ? OnExit : PassOffer);
        public TravelDestination OfferDestination => InParador ? TravelDestination.Ciudad : TravelDestination.Parador;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>La computadora o la ruleta tienen su ventana abierta.</summary>
        private bool OtherWindow => (market != null && market.IsOpen) || (roulette != null && roulette.IsOpen);

        /// <summary>Hay alguna ventana del Parador abierta (Cacho, la computadora o la ruleta).</summary>
        public bool AnyWindow => Open != Window.None || OtherWindow;

        /// <summary>Puede usar algo del Parador: no está preso ni viajando.</summary>
        public bool CanUse => Free && !Travel.Active;

        public ParadorSettings Settings => settings;

        /// <summary>Dónde están la computadora y la mesa de ruleta (para el minimapa).</summary>
        public Vector3? ComputerPosition => market != null ? market.ComputerPosition : (Vector3?)null;
        public Vector3? RoulettePosition => roulette != null ? roulette.SeatPosition : (Vector3?)null;

        public void Click() => clickSource?.Play();

        /// <summary>Se abrió la charla con Cacho (H).</summary>
        public event Action Talked;
        /// <summary>Terminó un viaje (ya en el destino).</summary>
        public event Action<TravelDestination> Arrived;

        /// <summary>Lo que dice Cacho en la charla: la misión guiada, si tiene algo que decir; si no, lo de siempre.</summary>
        public string TalkText
        {
            get
            {
                string line = mission != null ? mission.OwnerLine() : null;
                return line ?? "«¿Qué andás necesitando? Lavo plata al instante y te guardo efectivo en el escondite. " +
                    "El equipo, en la computadora del fondo; y si te sobra, la timba.»";
            }
        }

        private bool Free => custody == null || custody.State == null || custody.State.Status == CustodyStatus.Free;

        private bool PassOffer => !monitor.InCity && !passOfferSuppressed && monitor.LastCrossing == PassCrossingKind.LeftCity
            && Flat(player.transform.position - passPoint.position) <= settings.PassOfferRadius;

        /// <summary>
        /// El juego arranca en el Parador (GDD, hasta que exista el Penal en H3.3), salvo las demos viejas, que arrancan en el
        /// Puente ("-demo…", menos "-demo-parador", "-demo-mercado" y "-demo-mision") o con "-inicio-puente".
        /// </summary>
        public static bool StartsHere
        {
            get
            {
                if (CommandLine.Has("-inicio-puente")) return false;
                foreach (string arg in Environment.GetCommandLineArgs())
                {
                    if (arg.StartsWith("-demo", StringComparison.Ordinal) && arg != "-demo-parador" && arg != "-demo-mercado" && arg != "-demo-mision") return false;
                }
                return true;
            }
        }

        private void Awake()
        {
            tuning = settings.ToTuning();
            Stash = new CashStash(tuning.StashCapacity);
            if (clickSource != null) clickSource.clip = Litoral.Client.Robo.ProceduralSounds.Click();
        }

        private void OnEnable()
        {
            runner.Ticked += OnTick;
            monitor.Crossed += OnCrossed;
        }

        private void OnDisable()
        {
            runner.Ticked -= OnTick;
            monitor.Crossed -= OnCrossed;
            ModalUi.Panel = false;
        }

        private void Start()
        {
            if (!StartsHere) return;
            MoveTo(arrival.position, Heading(arrival.position, counter.position));
            Say("EL PARADOR", "Zona segura: sin roles ni policía. Cacho lava y guarda plata; en la computadora, equipo; al fondo, la timba.", true);
        }

        private void OnCrossed(PassCrossingKind kind, string pass)
        {
            if (kind == PassCrossingKind.EnteredCity) passOfferSuppressed = false;
        }

        private void Update()
        {
            NearCacho = InParador && Flat(player.transform.position - counter.position) <= tuning.InteractDistance;
            if (Open != Window.None)
            {
                UpdateWindow();
            }
            else if (keyboard.Active && !ModalUi.Open)
            {
                if (NearCacho && Free)
                {
                    cursor.Update(this, CachoOptions.Length);
                    if (Input.GetKeyDown(UseKey)) OpenWindow(CachoOptions[cursor.Index]);
                }
                else if (OfferTravel && (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))) StartTravel(OfferDestination);
            }
            if (!NearCacho) cursor.Reset();
            if (Open != Window.None && (!NearCacho || !Free)) CloseWindow();
            ModalUi.Panel = Open != Window.None || Travel.Active || OtherWindow;
            WatchMask();
        }

        // ------------------------------------------------------------------ ventanas de Cacho

        public void OpenWindow(Window window)
        {
            Open = window;
            Feedback = null;
            Amount = window == Window.Launder ? Bag.Cash : (Bag.Cash > 0 ? Mathf.Min(Bag.Cash, Stash.Room) : Stash.Amount);
            clickSource?.Play();
            if (window == Window.Talk)
            {
                Talk = TalkText;
                Talked?.Invoke();
            }
        }

        /// <summary>Lo que dijo Cacho al abrir la charla (queda fijo mientras está abierta).</summary>
        public string Talk { get; private set; }

        public void CloseWindow()
        {
            Open = Window.None;
            Feedback = null;
        }

        /// <summary>El monto más alto que tiene sentido en la ventana abierta.</summary>
        public int MaxAmount => Open == Window.Launder ? Bag.Cash : Mathf.Max(Mathf.Min(Bag.Cash, Stash.Room), Stash.Amount);

        public void SetAmount(int amount) => Amount = Mathf.Clamp(amount, 0, Mathf.Max(0, MaxAmount));

        private void UpdateWindow()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseWindow();
                return;
            }
            if (Open == Window.Talk)
            {
                if (Input.GetKeyDown(UseKey) || Input.GetKeyDown(KeyCode.Return)) CloseWindow();
                return;
            }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) SetAmount(Amount - AmountStep);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) SetAmount(Amount + AmountStep);
            if (Input.GetKeyDown(KeyCode.DownArrow)) SetAmount(Amount - AmountStep * 10);
            if (Input.GetKeyDown(KeyCode.UpArrow)) SetAmount(Amount + AmountStep * 10);
            if (Open == Window.Launder)
            {
                if (Input.GetKeyDown(UseKey) || Input.GetKeyDown(KeyCode.Return)) Launder();
            }
            else
            {
                if (Input.GetKeyDown(UseKey) || Input.GetKeyDown(KeyCode.Return)) Deposit();
            }
        }

        public void Launder()
        {
            int amount = Amount;
            int fee = ParadorSystem.Commission(amount, tuning);
            int net = ParadorSystem.Launder(bank.State, Bag, amount, tuning, out ParadorRefusal refusal);
            if (refusal != ParadorRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            clickSource?.Play();
            Tell($"Lavaste {Money(amount)}: Cacho se quedó {Money(fee)} y a la cuenta fueron {Money(net)} (ahora {Money(bank.State.Account.Balance)}).", true);
            Debug.Log($"[Litoral] Parador: lavó {amount}, comisión {fee}, a la cuenta {net}");
            SetAmount(Amount);
        }

        public void Deposit()
        {
            int moved = ParadorSystem.Deposit(Stash, Bag, Amount, out ParadorRefusal refusal);
            if (refusal != ParadorRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            clickSource?.Play();
            Tell($"Guardaste {Money(moved)}. En el escondite: {Money(Stash.Amount)} de {Money(Stash.Capacity)}. No se pierde si caés.", true);
            Debug.Log($"[Litoral] Parador: guardó {moved}, escondite {Stash.Amount}");
            SetAmount(Amount);
        }

        public void Withdraw()
        {
            int moved = ParadorSystem.Withdraw(Stash, Bag, Amount, out ParadorRefusal refusal);
            if (refusal != ParadorRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            clickSource?.Play();
            Tell($"Sacaste {Money(moved)}: ahora es efectivo encima y se pierde si te agarran.", true);
            Debug.Log($"[Litoral] Parador: sacó {moved}, escondite {Stash.Amount}");
            SetAmount(Amount);
        }

        public string RefusalText(ParadorRefusal refusal)
        {
            switch (refusal)
            {
                case ParadorRefusal.NoAccount: return "Para lavar hace falta una cuenta en el Banco Ribereño: se abre en la ventanilla, como vecino.";
                case ParadorRefusal.NoCash: return "No tenés efectivo encima.";
                case ParadorRefusal.InvalidAmount: return "Elegí cuánto (flechas, o T para todo).";
                case ParadorRefusal.StashFull: return $"El escondite está lleno ({Money(Stash.Capacity)}).";
                case ParadorRefusal.StashEmpty: return "El escondite está vacío.";
                default: return "";
            }
        }

        private void Tell(string text, bool good)
        {
            Feedback = text;
            FeedbackGood = good;
        }

        // ------------------------------------------------------------------ viaje

        public bool StartTravel(TravelDestination destination)
        {
            if (!Free || !TravelSystem.Start(Travel, destination, tuning)) return false;
            clickSource?.Play();
            ModalUi.Panel = true;
            Debug.Log($"[Litoral] Parador: viaje a {destination} a los {Time.time:0.0} s");
            return true;
        }

        private void OnTick(float deltaTime)
        {
            switch (TravelSystem.Tick(Travel, deltaTime))
            {
                case TravelEvent.Teleport:
                    if (Travel.Destination == TravelDestination.Parador)
                    {
                        MoveTo(arrival.position, Heading(arrival.position, counter.position));
                    }
                    else
                    {
                        MoveTo(cityArrival.position, cityArrival.eulerAngles.y);
                        passOfferSuppressed = true;
                    }
                    break;
                case TravelEvent.Arrived:
                    ModalUi.Panel = Open != Window.None || OtherWindow;
                    if (Travel.Destination == TravelDestination.Parador)
                        Say("LLEGASTE AL PARADOR", "Zona segura. Cacho en la barra; la computadora y la timba al fondo del bar.", true);
                    else
                        Say("VOLVISTE AL PUENTE", "Cruzalo para entrar a la Ciudad: a cara descubierta, como vecino; con el pasamontañas, como ladrón.", true);
                    Arrived?.Invoke(Travel.Destination);
                    break;
            }
        }

        /// <summary>Pone al jugador en <paramref name="position"/> sin pasar por el Paso (fuera de la Ciudad).</summary>
        public void MoveTo(Vector3 position, float yaw)
        {
            player.Teleport(position, yaw);
            if (shoulderCamera != null) shoulderCamera.Yaw = yaw;
            monitor.Teleport(position, inCity: false);
        }

        // ------------------------------------------------------------------ zona segura

        /// <summary>En el Parador no se puede poner el pasamontañas (sí sacárselo).</summary>
        public bool BlocksMask => InParador;

        private void WatchMask()
        {
            if (!InParador || !keyboard.Active || ModalUi.Open)
            {
                maskWarned = false;
                return;
            }
            if (Input.GetKeyDown(Litoral.Client.Roles.PlayerRoleController.MaskKey) && !maskWarned)
            {
                maskWarned = true;
                Say("ACÁ NO", "El Parador es zona segura: no se puede poner el pasamontañas.", false);
            }
            if (Input.GetKeyUp(Litoral.Client.Roles.PlayerRoleController.MaskKey)) maskWarned = false;
        }

        // ------------------------------------------------------------------ ayudas

        public void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        private static bool Inside(Vector3 p, Vector3 a, Vector3 b) =>
            p.x >= Mathf.Min(a.x, b.x) && p.x <= Mathf.Max(a.x, b.x) && p.z >= Mathf.Min(a.z, b.z) && p.z <= Mathf.Max(a.z, b.z);

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        public static float Heading(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        public static string Money(int amount) => BankController.Money(amount);
    }
}
