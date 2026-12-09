using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Robo;
using Litoral.Client.Roles;
using Litoral.Simulation.Banking;
using UnityEngine;

namespace Litoral.Client.Banking
{
    /// <summary>
    /// H3.1: el Banco Ribereño. Corre <see cref="BankSystem"/> en cada tick y lee el teclado
    /// (en la ventanilla, E una vez pide la cuenta y E otra vez confirma; en el cajero, E mantenida extrae).
    /// Las reglas las decide la simulación.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class BankController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private BankSettings settings;
        [Tooltip("Dónde se para el cliente frente a cada ventanilla")]
        [SerializeField] private Transform[] counters;
        [Tooltip("Dónde se para el cliente frente a cada cajero automático")]
        [SerializeField] private Transform[] atms;
        [Tooltip("La vereda frente a la puerta del banco (para el mapa)")]
        [SerializeField] private Transform entrance;
        [Tooltip("Ejes del banco: X a lo largo del frente, Z hacia adentro")]
        [SerializeField] private Transform frame;
        [SerializeField] private AudioSource clickSource;

        private BankTuning tuning;

        public BankState State { get; private set; }
        public BankTuning Tuning => tuning;
        /// <summary>Lo que lleva encima (el efectivo para abrir la cuenta y el que da el cajero).</summary>
        public Litoral.Simulation.Inventory.Backpack Bag => heist.Bag;
        /// <summary>La ventanilla más cercana al jugador.</summary>
        public Vector3 CounterPosition => Nearest(counters).position;
        /// <summary>El cajero más cercano al jugador.</summary>
        public Vector3 AtmPosition => Nearest(atms).position;
        public IReadOnlyList<Transform> Counters => counters;
        public IReadOnlyList<Transform> Atms => atms;
        public Vector3 EntrancePosition => entrance.position;
        /// <summary>Ejes del banco: X a lo largo del frente, Z hacia adentro (para la demo).</summary>
        public Transform Frame => frame;

        /// <summary>Es vecino (a cara descubierta, en la Ciudad): el único que puede abrir la cuenta.</summary>
        public bool IsNeighbor => roles.Role != null && roles.Role.CanOpenBankAccount;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;
        /// <summary>El aviso es una pregunta (fondo neutro, ni verde ni rojo).</summary>
        public bool MessageAsk { get; private set; }

        /// <summary>Demo grabada: mantiene la tecla.</summary>
        public bool HoldOverride { get; set; }

        /// <summary>Toque de E guardado hasta el próximo tick (el teclado se lee en cada cuadro, la simulación a 30 Hz).</summary>
        private bool pressLatched;

        /// <summary>Demo grabada: un toque de la tecla.</summary>
        public void Press() => pressLatched = true;

        private void Awake()
        {
            tuning = settings.ToTuning();
            State = new BankState();
            clickSource.clip = ProceduralSounds.Click();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void Update()
        {
            if (keyboard.Active && Input.GetKeyDown(UseKey)) pressLatched = true;
        }

        private void OnTick(float deltaTime)
        {
            bool hold = HoldOverride || (keyboard.Active && Input.GetKey(UseKey));
            var input = new BankInput { PressCounter = pressLatched, HoldWithdraw = hold };
            pressLatched = false;
            BankSystem.Tick(State, player.State, IsNeighbor, input, heist.Bag, tuning,
                CounterPosition.ToSimulation(), AtmPosition.ToSimulation(), deltaTime);
            foreach (BankEvent e in State.Events) OnEvent(e);
        }

        private void OnEvent(BankEvent e)
        {
            switch (e)
            {
                case BankEvent.ConfirmAsked:
                    clickSource.Play();
                    Say("¿ABRIR LA CUENTA?", $"Cuesta {Money(tuning.OpeningCost)} en efectivo y no se devuelve. Tocá {UseKey} de nuevo para confirmar.", true, ask: true);
                    break;
                case BankEvent.AccountOpened:
                    clickSource.Play();
                    Say("CUENTA ABIERTA", $"Pagaste {Money(tuning.OpeningCost)}. La cuenta arranca en $ 0 y se carga lavando: en el banco no se deposita efectivo.", true);
                    break;
                case BankEvent.ConfirmCancelled:
                    Say("NO ABRISTE LA CUENTA", "No confirmaste: no se cobró nada.", false);
                    break;
                case BankEvent.Withdrawn:
                    clickSource.Play();
                    Say("+ " + Money(State.LastWithdrawn) + " DEL CAJERO",
                        $"Ahora es efectivo: plata sucia, se pierde si te agarran. En la cuenta quedan {Money(State.Account.Balance)}.", true);
                    break;
                case BankEvent.WithdrawCancelled:
                    Say("EXTRACCIÓN CANCELADA", "Hay que quedarse frente al cajero hasta que salga la plata.", false);
                    break;
                case BankEvent.Refused:
                    Say("NO SE PUEDE", RefusalText(State.Refusal), false);
                    break;
            }
        }

        private Transform Nearest(Transform[] points)
        {
            Transform best = points[0];
            float distance = float.PositiveInfinity;
            Vector3 me = player.transform.position;
            foreach (Transform point in points)
            {
                float d = (point.position - me).sqrMagnitude;
                if (d < distance)
                {
                    distance = d;
                    best = point;
                }
            }
            return best;
        }

        public string RefusalText(BankRefusal refusal)
        {
            switch (refusal)
            {
                case BankRefusal.NotNeighbor: return "La cuenta se abre solo como vecino, a cara descubierta.";
                case BankRefusal.NotEnoughCash: return $"Abrir la cuenta cuesta {Money(tuning.OpeningCost)} en efectivo.";
                case BankRefusal.AlreadyOpen: return "Ya tenés cuenta en el Banco Ribereño.";
                case BankRefusal.NoAccount: return "El cajero necesita una cuenta: se abre en la ventanilla, como vecino.";
                case BankRefusal.NoBalance: return "La cuenta está en cero: se carga lavando la plata sucia.";
                case BankRefusal.NoRoom: return "La plata no entra en la mochila: hacé lugar (cada casilla junta hasta $ 25.000).";
                default: return "";
            }
        }

        private void Say(string title, string text, bool good, bool ask = false)
        {
            MessageAsk = ask;
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        public static string Money(int amount) => Litoral.Client.Interface.HudKit.Money(amount);
    }
}
