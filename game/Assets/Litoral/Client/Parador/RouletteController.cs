using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// H3.2 parte B: la ruleta de la timba del Parador. Un cero; se apuesta con el efectivo encima (fichas de $ 500, $ 1.000 y
    /// $ 5.000) hasta un tope por tiro; clic suma la ficha, clic derecho la saca, Espacio tira. Lo apostado queda puesto para
    /// repetir. Premios grandes: cartel. Las reglas están en <see cref="RouletteSystem"/>.
    /// </summary>
    public sealed class RouletteController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;
        public const KeyCode SpinKey = KeyCode.Space;
        public const KeyCode ClearKey = KeyCode.Backspace;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private ParadorController parador;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [Tooltip("Dónde se para el que juega (marca Parador_Ruleta)")]
        [SerializeField] private Transform seat;
        [SerializeField] private RouletteWheel wheel;

        private System.Random random;
        private readonly Queue<int> forced = new Queue<int>();

        public RouletteTuning Tuning { get; private set; }
        public RouletteState Table { get; } = new RouletteState();
        public bool IsOpen { get; private set; }
        public bool Near { get; private set; }
        public int ChipIndex { get; private set; } = 1;
        public int Chip => parador.Settings.Chips[Mathf.Clamp(ChipIndex, 0, parador.Settings.Chips.Length - 1)];
        public IReadOnlyList<int> Chips => parador.Settings.Chips;
        public string Feedback { get; private set; }
        public bool FeedbackGood { get; private set; }
        /// <summary>Cuándo salió el último premio grande (para el cartel).</summary>
        public float BigWinTime { get; private set; } = -100f;
        public int BigWinAmount { get; private set; }
        public int BigWinNumber { get; private set; }

        public Vector3 SeatPosition => seat.position;

        private void Awake()
        {
            Tuning = parador.Settings.ToRouletteTuning();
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
            else if (Near && parador.CanUse && keyboard.Active && !ModalUi.Open && Input.GetKeyDown(UseKey))
            {
                Open();
            }
        }

        public void Open()
        {
            IsOpen = true;
            ModalUi.Panel = true;
            Feedback = null;
            parador.Click();
        }

        public void Close()
        {
            IsOpen = false;
        }

        private void UpdateWindow()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            for (int i = 0; i < Chips.Count; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) SetChip(i);
            }
            if (Input.GetKeyDown(SpinKey)) Spin();
            if (Input.GetKeyDown(ClearKey)) ClearBets();
        }

        public void SetChip(int index)
        {
            ChipIndex = Mathf.Clamp(index, 0, Chips.Count - 1);
        }

        /// <summary>Clic en el tablero: suma la ficha elegida a ese lugar.</summary>
        public void Bet(RouletteBet bet)
        {
            RouletteRefusal refusal = RouletteSystem.Place(Table, bet, Chip, parador.Bag, Tuning);
            if (refusal != RouletteRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            Feedback = null;
            parador.Click();
        }

        /// <summary>Clic derecho: saca una ficha de ese lugar.</summary>
        public void Unbet(RouletteBet bet)
        {
            if (RouletteSystem.Remove(Table, bet, Chip) > 0) Feedback = null;
        }

        public void ClearBets()
        {
            RouletteSystem.Clear(Table);
            Feedback = null;
        }

        /// <summary>Demo grabada: el próximo número que sale (en vez del azar).</summary>
        public void ForceNext(int number) => forced.Enqueue(number);

        public void Spin()
        {
            int number = forced.Count > 0 ? forced.Dequeue() : RouletteSystem.Draw(random);
            RouletteRefusal refusal = RouletteSystem.Spin(Table, parador.Bag, Tuning, number);
            if (refusal != RouletteRefusal.None)
            {
                Tell(RefusalText(refusal), false);
                return;
            }
            Feedback = null;
            if (wheel != null) wheel.Spin(number, Tuning.SpinSeconds);
            Debug.Log($"[Litoral] Ruleta: tiró con {Table.Stake} apostado");
        }

        private void OnTick(float deltaTime)
        {
            if (!RouletteSystem.Tick(Table, parador.Bag, Tuning, deltaTime)) return;
            int n = Table.Number;
            string result = $"Salió {n} {ColorName(n)}";
            if (Table.Payout > 0)
                Tell($"{result} · ganaste {ParadorController.Money(Table.Payout)} (jugaste {ParadorController.Money(Table.Stake)}).", true);
            else
                Tell($"{result} · perdiste {ParadorController.Money(Table.Stake)}.", false);
            if (Table.Payout >= Tuning.BigWin)
            {
                BigWinTime = Time.time;
                BigWinAmount = Table.Payout;
                BigWinNumber = n;
            }
            if (!IsOpen) parador.Say(Table.Payout > 0 ? "GANASTE EN LA RULETA" : "PERDISTE EN LA RULETA", Feedback, Table.Payout > 0);
            Debug.Log($"[Litoral] Ruleta: salió {n}, jugó {Table.Stake}, pagó {Table.Payout}, efectivo {parador.Bag.Cash}");
        }

        public string RefusalText(RouletteRefusal refusal)
        {
            switch (refusal)
            {
                case RouletteRefusal.OverLimit: return $"El tope es {ParadorController.Money(Tuning.MaxTotalBet)} por tiro, sumando todo.";
                case RouletteRefusal.NoCash: return $"No te alcanza el efectivo encima ({ParadorController.Money(parador.Bag.Cash)}).";
                case RouletteRefusal.NoBets: return "Poné fichas en el tablero (clic) y después tirá.";
                case RouletteRefusal.Spinning: return "Esperá que pare la rueda.";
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
