using System;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Reglas de la ruleta del Parador (H3.2): un cero; la mesa gira sola por tiradas (apuestas abiertas con cuenta regresiva,
    /// después gira y paga). Las fichas salen del efectivo al ponerlas y vuelven al sacarlas; sin tope. Al pagar, el tablero
    /// queda limpio (no hay "repetir").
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

        /// <summary>
        /// Pone <paramref name="amount"/> en ese lugar del tablero: la ficha sale del efectivo encima en el momento. Solo con
        /// las apuestas abiertas; no hay tope.
        /// </summary>
        public static RouletteRefusal Place(RouletteState state, RouletteBet bet, int amount, Backpack bag)
        {
            if (state.Spinning) return RouletteRefusal.Closed;
            if (amount <= 0 || (bet.Kind == RouletteBetKind.Straight && (bet.Number < 0 || bet.Number > 36))) return RouletteRefusal.InvalidBet;
            if (!bag.TakeCash(amount)) return RouletteRefusal.NoCash;
            state.bets[bet] = state.Amount(bet) + amount;
            return RouletteRefusal.None;
        }

        /// <summary>Saca hasta <paramref name="amount"/> de ese lugar del tablero y lo devuelve al efectivo (con las apuestas abiertas).</summary>
        public static int Remove(RouletteState state, RouletteBet bet, int amount, Backpack bag)
        {
            if (state.Spinning || amount <= 0) return 0;
            int now = state.Amount(bet);
            int taken = Math.Min(now, amount);
            if (now - taken > 0) state.bets[bet] = now - taken;
            else state.bets.Remove(bet);
            bag.AddCash(taken);
            return taken;
        }

        /// <summary>Saca todas las fichas y las devuelve al efectivo (con las apuestas abiertas).</summary>
        public static int Clear(RouletteState state, Backpack bag)
        {
            if (state.Spinning) return 0;
            int total = state.Total;
            state.bets.Clear();
            bag.AddCash(total);
            return total;
        }

        /// <summary>Un número al azar de la rueda (0 a 36).</summary>
        public static int Draw(Random random) => random.Next(37);

        /// <summary>
        /// La mesa avanza sola: al terminar la cuenta regresiva se cierran las apuestas y sale el número de
        /// <paramref name="draw"/>; cuando para la rueda paga lo que ganó, limpia el tablero y abre la tirada siguiente.
        /// </summary>
        public static RouletteRound Tick(RouletteState state, Backpack bag, RouletteTuning tuning, float deltaTime, Func<int> draw)
        {
            state.Countdown -= deltaTime;
            if (state.Countdown > 0f) return RouletteRound.None;
            if (!state.Spinning)
            {
                state.Spinning = true;
                state.Number = draw();
                state.Stake = state.Total;
                state.Payout = 0;
                state.Countdown += tuning.SpinSeconds;
                return RouletteRound.BetsClosed;
            }
            state.Spinning = false;
            state.Settled = true;
            state.Round++;
            state.Payout = Payout(state.bets, state.Number, tuning);
            bag.AddCash(state.Payout);
            state.bets.Clear();
            state.Countdown += tuning.BettingSeconds;
            return RouletteRound.Paid;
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
