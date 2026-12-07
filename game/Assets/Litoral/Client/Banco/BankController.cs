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
    /// (E mantenida: en la ventanilla, abrir la cuenta; en el cajero, extraer). Las reglas las decide la simulación.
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
        [Tooltip("Dónde se para el cliente frente a la ventanilla")]
        [SerializeField] private Transform counter;
        [Tooltip("Dónde se para el cliente frente al cajero")]
        [SerializeField] private Transform atm;
        [Tooltip("La puerta del banco (para el mapa y el rumbo)")]
        [SerializeField] private Transform entrance;
        [SerializeField] private AudioSource clickSource;

        private BankTuning tuning;

        public BankState State { get; private set; }
        public BankTuning Tuning => tuning;
        /// <summary>Lo que lleva encima (el efectivo para abrir la cuenta y el que da el cajero).</summary>
        public Litoral.Simulation.Inventory.Backpack Bag => heist.Bag;
        public Vector3 CounterPosition => counter.position;
        public Vector3 AtmPosition => atm.position;
        public Vector3 EntrancePosition => entrance.position;
        /// <summary>Ejes del banco: X a lo largo de la fachada, Z hacia adentro (para la demo).</summary>
        public Transform Frame => entrance;

        /// <summary>Es vecino (a cara descubierta, en la Ciudad): el único que puede abrir la cuenta.</summary>
        public bool IsNeighbor => roles.Role != null && roles.Role.CanOpenBankAccount;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Demo grabada: mantiene la tecla.</summary>
        public bool HoldOverride { get; set; }

        private void Awake()
        {
            tuning = settings.ToTuning();
            State = new BankState();
            clickSource.clip = ProceduralSounds.Click();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void OnTick(float deltaTime)
        {
            bool hold = HoldOverride || (keyboard.Active && Input.GetKey(UseKey));
            var input = new BankInput { HoldOpen = hold, HoldWithdraw = hold };
            BankSystem.Tick(State, player.State, IsNeighbor, input, heist.Bag, tuning,
                counter.position.ToSimulation(), atm.position.ToSimulation(), deltaTime);
            foreach (BankEvent e in State.Events) OnEvent(e);
        }

        private void OnEvent(BankEvent e)
        {
            switch (e)
            {
                case BankEvent.AccountOpened:
                    clickSource.Play();
                    Say("CUENTA ABIERTA", $"Depositaste {Money(tuning.OpeningMinimum)} en el Banco Ribereño: es plata limpia, nadie te la saca.", true);
                    break;
                case BankEvent.OpenCancelled:
                    Say("TRÁMITE CANCELADO", "Hay que quedarse en la ventanilla hasta que termine.", false);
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

        public string RefusalText(BankRefusal refusal)
        {
            switch (refusal)
            {
                case BankRefusal.NotNeighbor: return "La cuenta se abre solo como vecino, a cara descubierta.";
                case BankRefusal.NotEnoughCash: return $"Para abrir la cuenta hay que depositar {Money(tuning.OpeningMinimum)} en efectivo.";
                case BankRefusal.AlreadyOpen: return "Ya tenés cuenta en el Banco Ribereño.";
                case BankRefusal.NoAccount: return "El cajero necesita una cuenta: se abre en la ventanilla, como vecino.";
                case BankRefusal.NoBalance: return "La cuenta está en cero.";
                default: return "";
            }
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        public static string Money(int amount) => RobberyController.Money(amount);
    }
}
