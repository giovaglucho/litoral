using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// H3.2 parte B (tiradas, sesión 19): la ruleta de la timba del Parador. Un cero; la mesa gira sola cada ~40 s: apuestas
    /// abiertas con cuenta regresiva, al llegar a cero "no va más", gira, paga y el tablero queda limpio. Fichas de $ 500,
    /// $ 1.000 y $ 5.000 que salen del efectivo encima al ponerlas (clic) y vuelven al sacarlas (clic derecho); sin tope.
    /// Si te alejás con fichas puestas, igual juegan. Premios grandes: cartel. Las reglas están en <see cref="RouletteSystem"/>.
    /// </summary>
    public sealed class RouletteController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;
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
        public RouletteState Table { get; private set; }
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
            Table = new RouletteState(Tuning.BettingSeconds);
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
            if (Input.GetKeyDown(ClearKey)) ClearBets();
        }

        public void SetChip(int index)
        {
            ChipIndex = Mathf.Clamp(index, 0, Chips.Count - 1);
        }

        /// <summary>Clic en el tablero: suma la ficha elegida a ese lugar.</summary>
        public void Bet(RouletteBet bet)
        {
            RouletteRefusal refusal = RouletteSystem.Place(Table, bet, Chip, parador.Bag);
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
            if (RouletteSystem.Remove(Table, bet, Chip, parador.Bag) > 0) Feedback = null;
        }

        public void ClearBets()
        {
            RouletteSystem.Clear(Table, parador.Bag);
            Feedback = null;
        }

        /// <summary>Demo grabada: el próximo número que sale (en vez del azar).</summary>
        public void ForceNext(int number) => forced.Enqueue(number);

        private int Draw() => forced.Count > 0 ? forced.Dequeue() : RouletteSystem.Draw(random);

        private void OnTick(float deltaTime)
        {
            switch (RouletteSystem.Tick(Table, parador.Bag, Tuning, deltaTime, Draw))
            {
                case RouletteRound.BetsClosed:
                    if (wheel != null) wheel.Spin(Table.Number, Tuning.SpinSeconds);
                    if (Table.Stake > 0) Feedback = null;
                    Debug.Log($"[Litoral] Ruleta: no va más, tirada {Table.Round + 1} con {Table.Stake} apostado");
                    break;
                case RouletteRound.Paid:
                    Paid();
                    break;
            }
        }

        private void Paid()
        {
            int n = Table.Number;
            Debug.Log($"[Litoral] Ruleta: salió {n}, jugó {Table.Stake}, pagó {Table.Payout}, efectivo {parador.Bag.Cash}");
            if (Table.Stake <= 0)
            {
                Feedback = null;
                return;
            }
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
        }

        /// <summary>Cuenta regresiva para mostrar: segundos enteros que faltan (redondeado para arriba).</summary>
        public int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt(Table.Countdown));

        public string RefusalText(RouletteRefusal refusal)
        {
            switch (refusal)
            {
                case RouletteRefusal.NoCash: return $"No te alcanza el efectivo encima ({ParadorController.Money(parador.Bag.Cash)}).";
                case RouletteRefusal.Closed: return "No va más: esperá que pare la rueda y apostá en la tirada siguiente.";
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
