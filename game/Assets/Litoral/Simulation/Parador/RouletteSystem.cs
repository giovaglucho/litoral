using System;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Reglas de la ruleta del Parador (H3.2): un cero, se apuesta con el efectivo encima hasta un tope por tiro, se cobra al
    /// tirar y se paga cuando la rueda deja de girar. Lo apostado queda en el tablero para repetir.
    /// </summary>
    public static class RouletteSystem
    {
        /// <summary>Los números en el orden de la rueda (un cero), en el sentido de las agujas del reloj.</summary>
        public static readonly int[] WheelOrder =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
            5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26,
        };

        private static readonly bool[] red = BuildRed();

        public static bool IsRed(int number) => number >= 1 && number <= 36 && red[number];
        public static bool IsBlack(int number) => number >= 1 && number <= 36 && !red[number];

        public static bool Wins(RouletteBet bet, int number)
        {
            if (number == 0) return bet.Kind == RouletteBetKind.Straight && bet.Number == 0;
            switch (bet.Kind)
            {
                case RouletteBetKind.Straight: return bet.Number == number;
                case RouletteBetKind.Dozen1: return number <= 12;
                case RouletteBetKind.Dozen2: return number >= 13 && number <= 24;
                case RouletteBetKind.Dozen3: return number >= 25;
                case RouletteBetKind.Red: return IsRed(number);
                case RouletteBetKind.Black: return IsBlack(number);
                case RouletteBetKind.Even: return number % 2 == 0;
                case RouletteBetKind.Odd: return number % 2 == 1;
                case RouletteBetKind.Low: return number <= 18;
                case RouletteBetKind.High: return number >= 19;
                default: return false;
            }
        }

        public static int Multiplier(RouletteBetKind kind, RouletteTuning tuning)
        {
            switch (kind)
            {
                case RouletteBetKind.Straight: return tuning.StraightPayout;
                case RouletteBetKind.Dozen1:
                case RouletteBetKind.Dozen2:
                case RouletteBetKind.Dozen3: return tuning.DozenPayout;
                default: return tuning.EvenMoneyPayout;
            }
        }

        /// <summary>Suma <paramref name="amount"/> a ese lugar del tablero, si no pasa el tope ni el efectivo encima.</summary>
        public static RouletteRefusal Place(RouletteState state, RouletteBet bet, int amount, Backpack bag, RouletteTuning tuning)
        {
            if (state.Spinning) return RouletteRefusal.Spinning;
            if (amount <= 0 || (bet.Kind == RouletteBetKind.Straight && (bet.Number < 0 || bet.Number > 36))) return RouletteRefusal.InvalidBet;
            int total = state.Total + amount;
            if (total > tuning.MaxTotalBet) return RouletteRefusal.OverLimit;
            if (total > bag.Cash) return RouletteRefusal.NoCash;
            state.bets[bet] = state.Amount(bet) + amount;
            return RouletteRefusal.None;
        }

        /// <summary>Saca hasta <paramref name="amount"/> de ese lugar del tablero (no se cobra: se cobra al tirar).</summary>
        public static int Remove(RouletteState state, RouletteBet bet, int amount)
        {
            if (state.Spinning || amount <= 0) return 0;
            int now = state.Amount(bet);
            int taken = Math.Min(now, amount);
            if (now - taken > 0) state.bets[bet] = now - taken;
            else state.bets.Remove(bet);
            return taken;
        }

        public static void Clear(RouletteState state)
        {
            if (!state.Spinning) state.bets.Clear();
        }

        /// <summary>Un número al azar de la rueda (0 a 36).</summary>
        public static int Draw(Random random) => random.Next(37);

        /// <summary>Tira: cobra lo apostado y fija el número que va a salir. Se paga en <see cref="Tick"/> al terminar de girar.</summary>
        public static RouletteRefusal Spin(RouletteState state, Backpack bag, RouletteTuning tuning, int number)
        {
            if (state.Spinning) return RouletteRefusal.Spinning;
            int total = state.Total;
            if (total <= 0) return RouletteRefusal.NoBets;
            if (total > tuning.MaxTotalBet) return RouletteRefusal.OverLimit;
            if (!bag.TakeCash(total)) return RouletteRefusal.NoCash;
            state.staked.Clear();
            foreach (var pair in state.bets) state.staked[pair.Key] = pair.Value;
            state.Spinning = true;
            state.Settled = false;
            state.Elapsed = 0f;
            state.Number = number;
            state.Stake = total;
            state.Payout = 0;
            return RouletteRefusal.None;
        }

        /// <summary>Avanza la rueda; al terminar de girar paga y devuelve true (una sola vez).</summary>
        public static bool Tick(RouletteState state, Backpack bag, RouletteTuning tuning, float deltaTime)
        {
            if (!state.Spinning) return false;
            state.Elapsed += deltaTime;
            if (state.Elapsed < tuning.SpinSeconds) return false;
            state.Spinning = false;
            state.Settled = true;
            state.Payout = Payout(state.staked, state.Number, tuning);
            bag.AddCash(state.Payout);
            return true;
        }

        public static int Payout(System.Collections.Generic.IReadOnlyDictionary<RouletteBet, int> bets, int number, RouletteTuning tuning)
        {
            int payout = 0;
            foreach (var pair in bets)
            {
                if (Wins(pair.Key, number)) payout += pair.Value * Multiplier(pair.Key.Kind, tuning);
            }
            return payout;
        }

        private static bool[] BuildRed()
        {
            var table = new bool[37];
            foreach (int n in new[] { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 }) table[n] = true;
            return table;
        }
    }
}
