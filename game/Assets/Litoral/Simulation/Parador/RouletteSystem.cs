using System;
using System.Collections.Generic;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Reglas de la ruleta del Parador (H3.2; con fichas desde la sesión 19, como en el género): un cero; la mesa gira sola
    /// por tiradas (20 s de apuestas, 15 s de giro, 8 s de resultado). Se juega solo con fichas, que son objetos de la
    /// mochila: salen al ponerlas y vuelven al sacarlas; las ganancias se pagan en fichas. Tope por lugar del tablero. Las
    /// fichas se cambian 1 a 1 por efectivo en la mesa (<see cref="BuyChips"/>, <see cref="SellChips"/>).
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
        /// Pone una ficha de ese valor en ese lugar del tablero: sale de la mochila en el momento. Solo con las apuestas
        /// abiertas, si tiene esa ficha y sin pasar el tope del lugar.
        /// </summary>
        public static RouletteRefusal Place(RouletteState state, RouletteBet bet, int chip, Backpack bag, RouletteTuning tuning)
        {
            if (!state.Open) return RouletteRefusal.Closed;
            if (chip < 0 || chip >= tuning.ChipCount || (bet.Kind == RouletteBetKind.Straight && (bet.Number < 0 || bet.Number > 36)))
                return RouletteRefusal.InvalidBet;
            LootItem item = tuning.Chip(chip);
            if (bag.Grid.CountOf(item.Name) <= 0) return RouletteRefusal.NoChips;
            if (tuning.MaxBet > 0 && state.Amount(bet) + item.Value > tuning.MaxBet) return RouletteRefusal.OverLimit;
            bag.Grid.TakeOne(item.Name);
            state.bets[bet] = state.Amount(bet) + item.Value;
            if (!state.chips.TryGetValue(bet, out List<int> list)) state.chips[bet] = list = new List<int>();
            list.Add(chip);
            return RouletteRefusal.None;
        }

        /// <summary>Saca la última ficha puesta en ese lugar y la devuelve a la mochila (con las apuestas abiertas).</summary>
        public static RouletteRefusal Remove(RouletteState state, RouletteBet bet, Backpack bag, RouletteTuning tuning)
        {
            if (!state.Open) return RouletteRefusal.Closed;
            if (!state.chips.TryGetValue(bet, out List<int> list) || list.Count == 0) return RouletteRefusal.InvalidBet;
            int chip = list[list.Count - 1];
            LootItem item = tuning.Chip(chip);
            if (bag.Grid.Add(item, 1) == 0) return RouletteRefusal.NoRoom;
            list.RemoveAt(list.Count - 1);
            int left = state.Amount(bet) - item.Value;
            if (list.Count > 0 && left > 0) state.bets[bet] = left;
            else
            {
                state.bets.Remove(bet);
                state.chips.Remove(bet);
            }
            return RouletteRefusal.None;
        }

        /// <summary>
        /// Saca todas las fichas del tablero y las devuelve a la mochila (con las apuestas abiertas); las que no entran quedan
        /// en la mesa para retirar. Devuelve cuánto valían.
        /// </summary>
        public static int Clear(RouletteState state, Backpack bag, RouletteTuning tuning)
        {
            if (!state.Open) return 0;
            int total = state.Total;
            var back = new int[tuning.ChipCount];
            foreach (List<int> list in state.chips.Values)
            {
                foreach (int chip in list) back[chip]++;
            }
            state.bets.Clear();
            state.chips.Clear();
            for (int i = 0; i < back.Length; i++)
            {
                if (back[i] == 0) continue;
                int added = bag.Grid.Add(tuning.Chip(i), back[i]);
                state.Pending[i] += back[i] - added;
            }
            return total;
        }

        /// <summary>Un número al azar de la rueda (0 a 36).</summary>
        public static int Draw(Random random) => random.Next(37);

        /// <summary>
        /// La mesa avanza sola: al terminar la cuenta regresiva se cierran las apuestas y sale el número de
        /// <paramref name="draw"/>; cuando para la rueda paga en fichas lo que ganó; después de mostrar el resultado limpia el
        /// tablero y abre la tirada siguiente.
        /// </summary>
        public static RouletteRound Tick(RouletteState state, Backpack bag, RouletteTuning tuning, float deltaTime, Func<int> draw)
        {
            state.Countdown -= deltaTime;
            if (state.Countdown > 0f) return RouletteRound.None;
            switch (state.Phase)
            {
                case RoulettePhase.Betting:
                    state.Phase = RoulettePhase.Spinning;
                    state.Number = draw();
                    state.Stake = state.Total;
                    state.Payout = 0;
                    state.Countdown += tuning.SpinSeconds;
                    return RouletteRound.BetsClosed;
                case RoulettePhase.Spinning:
                    state.Phase = RoulettePhase.Result;
                    state.Settled = true;
                    state.Round++;
                    state.Payout = Payout(state.bets, state.Number, tuning);
                    PayChips(state, bag, tuning, state.Payout);
                    state.Countdown += tuning.ResultSeconds;
                    return RouletteRound.Paid;
                default:
                    state.Phase = RoulettePhase.Betting;
                    state.bets.Clear();
                    state.chips.Clear();
                    state.Countdown += tuning.BettingSeconds;
                    return RouletteRound.Opened;
            }
        }

        /// <summary>
        /// Paga <paramref name="amount"/> en fichas, de las más grandes a las más chicas (menos casillas). Las que no entran
        /// en la mochila quedan en la mesa (<see cref="RouletteState.Pending"/>).
        /// </summary>
        public static void PayChips(RouletteState state, Backpack bag, RouletteTuning tuning, int amount)
        {
            for (int i = tuning.ChipCount - 1; i >= 0 && amount > 0; i--)
            {
                int value = tuning.ChipValues[i];
                int count = amount / value;
                if (count == 0) continue;
                amount -= count * value;
                int added = bag.Grid.Add(tuning.Chip(i), count);
                state.Pending[i] += count - added;
            }
        }

        /// <summary>Pasa a la mochila las fichas que quedaron en la mesa (lo que entre). Devuelve cuánto valían.</summary>
        public static int Collect(RouletteState state, Backpack bag, RouletteTuning tuning)
        {
            int collected = 0;
            // De las más grandes a las más chicas: con poco lugar, entra lo que más vale.
            for (int i = (state.Pending.Length < tuning.ChipCount ? state.Pending.Length : tuning.ChipCount) - 1; i >= 0; i--)
            {
                if (state.Pending[i] <= 0) continue;
                int added = bag.Grid.Add(tuning.Chip(i), state.Pending[i]);
                state.Pending[i] -= added;
                collected += added * tuning.ChipValues[i];
            }
            return collected;
        }

        public static int PendingValue(RouletteState state, RouletteTuning tuning)
        {
            int total = 0;
            for (int i = 0; i < state.Pending.Length && i < tuning.ChipCount; i++) total += state.Pending[i] * tuning.ChipValues[i];
            return total;
        }

        // ------------------------------------------------------------------ el cambio (Exchange)

        /// <summary>
        /// Compra <paramref name="count"/> fichas de ese valor con el efectivo encima, 1 a 1 y sin comisión. Todo o nada: si no
        /// alcanza la plata o no entran en la mochila (contando el lugar que libera la plata), no compra.
        /// </summary>
        public static RouletteRefusal BuyChips(Backpack bag, RouletteTuning tuning, int chip, int count)
        {
            if (chip < 0 || chip >= tuning.ChipCount || count <= 0) return RouletteRefusal.InvalidBet;
            LootItem item = tuning.Chip(chip);
            int cost = item.Value * count;
            if (bag.Cash < cost) return RouletteRefusal.NoCash;
            GridInventory test = bag.Grid.Clone();
            test.TakeAmount(LootItem.CashName, cost);
            if (test.Add(item, count) < count) return RouletteRefusal.NoRoom;
            bag.TakeCash(cost);
            bag.Grid.Add(item, count);
            return RouletteRefusal.None;
        }

        /// <summary>Vende <paramref name="count"/> fichas de ese valor por efectivo, 1 a 1. Todo o nada (la plata tiene que entrar).</summary>
        public static RouletteRefusal SellChips(Backpack bag, RouletteTuning tuning, int chip, int count)
        {
            if (chip < 0 || chip >= tuning.ChipCount || count <= 0) return RouletteRefusal.InvalidBet;
            LootItem item = tuning.Chip(chip);
            if (bag.Grid.CountOf(item.Name) < count) return RouletteRefusal.NoChips;
            int cash = item.Value * count;
            GridInventory test = bag.Grid.Clone();
            test.TakeAmount(item.Name, count);
            if (test.Add(LootItem.Money, cash) < cash) return RouletteRefusal.NoRoom;
            bag.Grid.TakeAmount(item.Name, count);
            bag.AddCash(cash);
            return RouletteRefusal.None;
        }

        /// <summary>
        /// El cambio de la ventana: <paramref name="counts"/> fichas de cada valor, compradas (<paramref name="buy"/>) o
        /// vendidas, todo junto y todo o nada. Devuelve por qué no, o None si lo hizo.
        /// </summary>
        public static RouletteRefusal Exchange(Backpack bag, RouletteTuning tuning, int[] counts, bool buy, bool apply = true)
        {
            int cash = 0, total = 0;
            for (int i = 0; i < counts.Length && i < tuning.ChipCount; i++)
            {
                if (counts[i] < 0) return RouletteRefusal.InvalidBet;
                total += counts[i];
                cash += counts[i] * tuning.ChipValues[i];
                if (!buy && bag.Grid.CountOf(tuning.Chip(i).Name) < counts[i]) return RouletteRefusal.NoChips;
            }
            if (total == 0) return RouletteRefusal.InvalidBet;
            if (buy && bag.Cash < cash) return RouletteRefusal.NoCash;
            GridInventory test = bag.Grid.Clone();
            if (!Swap(test, tuning, counts, buy, cash)) return RouletteRefusal.NoRoom;
            if (apply) Swap(bag.Grid, tuning, counts, buy, cash);
            return RouletteRefusal.None;
        }

        private static bool Swap(GridInventory grid, RouletteTuning tuning, int[] counts, bool buy, int cash)
        {
            bool fits = true;
            if (buy)
            {
                grid.TakeAmount(LootItem.CashName, cash);
                for (int i = 0; i < counts.Length && i < tuning.ChipCount; i++)
                {
                    if (counts[i] > 0) fits &= grid.Add(tuning.Chip(i), counts[i]) == counts[i];
                }
            }
            else
            {
                for (int i = 0; i < counts.Length && i < tuning.ChipCount; i++)
                {
                    if (counts[i] > 0) grid.TakeAmount(tuning.Chip(i).Name, counts[i]);
                }
                fits = grid.Add(LootItem.Money, cash) == cash;
            }
            return fits;
        }

        /// <summary>Cuántas fichas de ese valor se pueden comprar ahora (alcanza la plata y entran).</summary>
        public static int MaxBuy(Backpack bag, RouletteTuning tuning, int chip)
        {
            if (chip < 0 || chip >= tuning.ChipCount) return 0;
            LootItem item = tuning.Chip(chip);
            int max = bag.Cash / item.Value;
            return Largest(max, n =>
            {
                GridInventory test = bag.Grid.Clone();
                test.TakeAmount(LootItem.CashName, item.Value * n);
                return test.Add(item, n) == n;
            });
        }

        /// <summary>Cuántas fichas de ese valor se pueden vender ahora (las tiene y la plata entra).</summary>
        public static int MaxSell(Backpack bag, RouletteTuning tuning, int chip)
        {
            if (chip < 0 || chip >= tuning.ChipCount) return 0;
            LootItem item = tuning.Chip(chip);
            int max = bag.Grid.CountOf(item.Name);
            return Largest(max, n =>
            {
                GridInventory test = bag.Grid.Clone();
                test.TakeAmount(item.Name, n);
                return test.Add(LootItem.Money, item.Value * n) == item.Value * n;
            });
        }

        /// <summary>
        /// El mayor n entre 0 y <paramref name="max"/> que cumple. No es monótono (vender todas las fichas libera su casilla
        /// y vender algunas no), así que se prueba de arriba abajo; casi siempre cumple el primero.
        /// </summary>
        private static int Largest(int max, Func<int, bool> fits)
        {
            for (int n = max, tries = 0; n > 0 && tries < 4000; n--, tries++)
            {
                if (fits(n)) return n;
            }
            return 0;
        }

        public static int Payout(IReadOnlyDictionary<RouletteBet, int> bets, int number, RouletteTuning tuning)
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
