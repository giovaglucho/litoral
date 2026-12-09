using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// La ruleta de la timba del Parador (H3.2 parte B; con fichas desde la sesión 19, como en el género). Junto a la mesa, la
    /// rueda del mouse elige entre <b>Jugar</b> y <b>Cambiar</b> y la E abre. Se juega solo con fichas, que son objetos de la
    /// mochila ($ 1.000 a $ 100.000, 100 por casilla): clic pone la ficha elegida, clic derecho saca la última, X saca todo,
    /// Tab va al cambio. El cambio compra fichas con el efectivo encima o las vende, 1 a 1 y sin comisión. La mesa gira sola:
    /// 20 s de apuestas, 15 s de giro y 8 s de resultado; paga en fichas, y las que no entran quedan en la mesa hasta que
    /// haya lugar. Si te alejás con fichas puestas, igual juegan. Las reglas están en <see cref="RouletteSystem"/>.
    /// </summary>
    public sealed class RouletteController : MonoBehaviour
    {
        public enum Window { None, Play, Exchange }
        public enum TableOption { Play, Exchange }

        public const KeyCode UseKey = MenuCursor.UseKey;
        public const KeyCode ClearKey = KeyCode.X;
        public const KeyCode SwitchKey = KeyCode.Tab;
        public static readonly TableOption[] TableOptions = { TableOption.Play, TableOption.Exchange };

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private ParadorController parador;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [Tooltip("Dónde se para el que juega (marca Parador_Ruleta)")]
        [SerializeField] private Transform seat;
        [SerializeField] private RouletteWheel wheel;

        private System.Random random;
        private readonly Queue<int> forced = new Queue<int>();
        private readonly MenuCursor cursor = new MenuCursor();

        public RouletteTuning Tuning { get; private set; }
        public RouletteState Table { get; private set; }
        public Window Open { get; private set; }
        public bool IsOpen => Open != Window.None;
        public bool Near { get; private set; }
        /// <summary>La opción elegida en el menú junto a la mesa (Jugar o Cambiar).</summary>
        public int Selected => cursor.Index;
        /// <summary>La ficha que se pone con el clic (índice del valor).</summary>
        public int ChipIndex { get; private set; }
        /// <summary>En el cambio: true = pestaña Fichas (comprar), false = Dinero (vender).</summary>
        public bool BuyTab { get; private set; } = true;
        /// <summary>En el cambio: cuántas de cada valor.</summary>
        public int[] Quantities { get; private set; }
        public string Feedback { get; private set; }
        public bool FeedbackGood { get; private set; }
        /// <summary>Cuándo salió el último premio grande (para el cartel).</summary>
        public float BigWinTime { get; private set; } = -100f;
        public int BigWinAmount { get; private set; }
        public int BigWinNumber { get; private set; }

        public Vector3 SeatPosition => seat.position;
        public Backpack Bag => parador.Bag;

        private void Awake()
        {
            Tuning = parador.Settings.ToRouletteTuning();
            Table = new RouletteState(Tuning.BettingSeconds, Tuning.ChipCount);
            Quantities = new int[Tuning.ChipCount];
            int seed = int.TryParse(CommandLine.Get("-semilla-ruleta"), out int fixedSeed) ? fixedSeed : System.Environment.TickCount;
            random = new System.Random(seed);
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void Update()
        {
            Near = parador.InParador && Flat(player.transform.position - seat.position) <= parador.Tuning.InteractDistance + 0.4f;
            if (IsOpen)
            {
                if (!Near || !parador.CanUse) Close();
                else UpdateWindow();
            }
            else if (Near && parador.CanUse && keyboard.Active && !ModalUi.Open)
            {
                cursor.Update(this, TableOptions.Length);
                if (Input.GetKeyDown(UseKey)) Use(TableOptions[cursor.Index]);
            }
            if (!Near) cursor.Reset();
        }

        /// <summary>Elige una opción del menú a mano (las demos).</summary>
        public void Select(TableOption option) => cursor.Set(System.Array.IndexOf(TableOptions, option));

        public void Use(TableOption option) => Show(option == TableOption.Play ? Window.Play : Window.Exchange);

        public void Show(Window window)
        {
            if (window == Window.None)
            {
                Close();
                return;
            }
            Open = window;
            ModalUi.Panel = true;
            Feedback = null;
            if (window == Window.Play) PickOwnedChip();
            else System.Array.Clear(Quantities, 0, Quantities.Length);
            CollectPending();
            parador.Click();
        }

        public void Close()
        {
            Open = Window.None;
        }

        private void UpdateWindow()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Del cambio se vuelve a jugar si se vino de ahí; si no, se cierra.
                Close();
                return;
            }
            if (Input.GetKeyDown(SwitchKey))
            {
                Show(Open == Window.Play ? Window.Exchange : Window.Play);
                return;
            }
            if (Open == Window.Play)
            {
                for (int i = 0; i < Tuning.ChipCount; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) SetChip(i);
                }
                if (Input.GetKeyDown(ClearKey)) ClearBets();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmExchange();
        }

        // ------------------------------------------------------------------ jugar

        /// <summary>Cuántas fichas de ese valor lleva en la mochila.</summary>
        public int Owned(int chip) => Bag.Grid.CountOf(Tuning.Chip(chip).Name);

        public int OwnedValue
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Tuning.ChipCount; i++) total += Owned(i) * Tuning.ChipValues[i];
                return total;
            }
        }

        public void SetChip(int index)
        {
            ChipIndex = Mathf.Clamp(index, 0, Tuning.ChipCount - 1);
        }

        /// <summary>Si la ficha elegida se acabó, elige la más chica que tenga.</summary>
        private void PickOwnedChip()
        {
            if (Owned(ChipIndex) > 0) return;
            for (int i = 0; i < Tuning.ChipCount; i++)
            {
                if (Owned(i) <= 0) continue;
                ChipIndex = i;
                return;
            }
        }

        /// <summary>Clic en el tablero: pone la ficha elegida en ese lugar.</summary>
        public void Bet(RouletteBet bet)
        {
            RouletteRefusal refusal = RouletteSystem.Place(Table, bet, ChipIndex, Bag, Tuning);
            if (refusal != RouletteRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            Feedback = null;
            PickOwnedChip();
            parador.Click();
        }

        /// <summary>Clic derecho: saca la última ficha de ese lugar.</summary>
        public void Unbet(RouletteBet bet)
        {
            RouletteRefusal refusal = RouletteSystem.Remove(Table, bet, Bag, Tuning);
            if (refusal == RouletteRefusal.None) Feedback = null;
            else if (refusal != RouletteRefusal.InvalidBet) Tell(RefusalText(refusal), false);
        }

        public void ClearBets()
        {
            if (!Table.Open)
            {
                Tell(RefusalText(RouletteRefusal.Closed), false);
                return;
            }
            RouletteSystem.Clear(Table, Bag, Tuning);
            Feedback = null;
        }

        /// <summary>Pasa a la mochila las fichas ganadas que quedaron en la mesa (lo que entre).</summary>
        public void CollectPending()
        {
            if (!Table.HasPending) return;
            int collected = RouletteSystem.Collect(Table, Bag, Tuning);
            if (Table.HasPending)
                Tell($"Quedan fichas por {ParadorController.Money(RouletteSystem.PendingValue(Table, Tuning))} en la mesa: no te entran, hacé lugar.", false);
            else if (collected > 0)
                Tell($"Retiraste de la mesa fichas por {ParadorController.Money(collected)}.", true);
        }

        // ------------------------------------------------------------------ cambiar

        public void SetTab(bool buy)
        {
            if (BuyTab == buy) return;
            BuyTab = buy;
            System.Array.Clear(Quantities, 0, Quantities.Length);
            Feedback = null;
        }

        public void SetQuantity(int chip, int count)
        {
            if (chip < 0 || chip >= Quantities.Length) return;
            Quantities[chip] = Mathf.Clamp(count, 0, MaxQuantity(chip));
            Feedback = null;
        }

        /// <summary>Lo más que se puede poner en esa fila, contando lo que ya se eligió en las otras.</summary>
        public int MaxQuantity(int chip)
        {
            if (!BuyTab) return Owned(chip);
            int others = ExchangeCash - Quantities[chip] * Tuning.ChipValues[chip];
            return Mathf.Max(0, (Bag.Cash - others) / Tuning.ChipValues[chip]);
        }

        /// <summary>La plata que mueve el cambio elegido.</summary>
        public int ExchangeCash
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Quantities.Length; i++) total += Quantities[i] * Tuning.ChipValues[i];
                return total;
            }
        }

        /// <summary>Por qué no se puede hacer el cambio elegido (None si se puede).</summary>
        public RouletteRefusal ExchangeCheck => RouletteSystem.Exchange(Bag, Tuning, Quantities, BuyTab, apply: false);

        public void ConfirmExchange()
        {
            int cash = ExchangeCash;
            RouletteRefusal refusal = RouletteSystem.Exchange(Bag, Tuning, Quantities, BuyTab);
            if (refusal != RouletteRefusal.None)
            {
                Tell(refusal == RouletteRefusal.InvalidBet ? "Elegí cuántas fichas (− y +)." : RefusalText(refusal), false);
                return;
            }
            System.Array.Clear(Quantities, 0, Quantities.Length);
            Tell(BuyTab ? $"Compraste fichas por {ParadorController.Money(cash)}: están en la mochila."
                : $"Cambiaste fichas por {ParadorController.Money(cash)} en efectivo.", true);
            parador.Click();
            Debug.Log($"[Litoral] Ruleta: cambio ({(BuyTab ? "compra" : "venta")}) por {cash}, efectivo {Bag.Cash}, fichas {OwnedValue}");
        }

        /// <summary>Casillas libres de la mochila (se ve en el cambio).</summary>
        public int FreeCells => Bag.Grid.Width * Bag.Grid.Height - Bag.Grid.UsedCells;

        // ------------------------------------------------------------------ la mesa

        /// <summary>Demo grabada: el próximo número que sale (en vez del azar).</summary>
        public void ForceNext(int number) => forced.Enqueue(number);

        private int Draw() => forced.Count > 0 ? forced.Dequeue() : RouletteSystem.Draw(random);

        private void OnTick(float deltaTime)
        {
            switch (RouletteSystem.Tick(Table, Bag, Tuning, deltaTime, Draw))
            {
                case RouletteRound.BetsClosed:
                    if (wheel != null) wheel.Spin(Table.Number, Tuning.SpinSeconds);
                    if (Table.Stake > 0) Feedback = null;
                    Debug.Log($"[Litoral] Ruleta: no va más, tirada {Table.Round + 1} con {Table.Stake} apostado");
                    break;
                case RouletteRound.Paid:
                    Paid();
                    break;
                case RouletteRound.Opened:
                    if (Open == Window.Play) PickOwnedChip();
                    break;
            }
        }

        private void Paid()
        {
            int n = Table.Number;
            Debug.Log($"[Litoral] Ruleta: salió {n}, jugó {Table.Stake}, pagó {Table.Payout} en fichas, fichas {OwnedValue}");
            if (Table.Stake <= 0)
            {
                Feedback = null;
                return;
            }
            string result = $"Salió {n} {ColorName(n)}";
            if (Table.Payout > 0)
            {
                string extra = Table.HasPending ? " Parte no te entra: queda en la mesa hasta que hagas lugar." : "";
                Tell($"{result} · ganaste {ParadorController.Money(Table.Payout)} en fichas (jugaste {ParadorController.Money(Table.Stake)}).{extra}", true);
            }
            else
                Tell($"{result} · perdiste {ParadorController.Money(Table.Stake)} en fichas.", false);
            if (Table.Payout >= Tuning.BigWin)
            {
                BigWinTime = Time.time;
                BigWinAmount = Table.Payout;
                BigWinNumber = n;
            }
            if (!IsOpen) parador.Say(Table.Payout > 0 ? "GANASTE EN LA RULETA" : "PERDISTE EN LA RULETA", Feedback, Table.Payout > 0);
        }

        /// <summary>Cuenta regresiva para mostrar: segundos enteros que faltan (redondeado para arriba).</summary>
        public int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt(Table.Countdown));

        public string RefusalText(RouletteRefusal refusal)
        {
            switch (refusal)
            {
                case RouletteRefusal.NoCash: return $"No te alcanza el efectivo encima ({ParadorController.Money(Bag.Cash)}).";
                case RouletteRefusal.Closed: return "No va más: esperá la tirada siguiente.";
                case RouletteRefusal.NoChips:
                    return Open == Window.Exchange ? "No tenés esas fichas."
                        : $"No tenés fichas de {ParadorController.Money(Tuning.ChipValues[ChipIndex])}: se compran en Cambiar (Tab), con el efectivo encima.";
                case RouletteRefusal.OverLimit: return $"Tope de la mesa: {ParadorController.Money(Tuning.MaxBet)} por lugar.";
                case RouletteRefusal.NoRoom: return "No entra en la mochila: hacé lugar.";
                default: return "";
            }
        }

        public static string ColorName(int number) =>
            number == 0 ? "verde" : RouletteSystem.IsRed(number) ? "rojo" : "negro";

        private void Tell(string text, bool good)
        {
            Feedback = text;
            FeedbackGood = good;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
