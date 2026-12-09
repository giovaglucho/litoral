using System.Collections.Generic;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// La mesa de ruleta, que gira sola por tiradas: apuestas abiertas con cuenta regresiva, gira, paga en fichas y el
    /// tablero queda limpio para la tirada siguiente.
    /// </summary>
    public sealed class RouletteState
    {
        internal readonly Dictionary<RouletteBet, int> bets = new Dictionary<RouletteBet, int>();
        /// <summary>Qué fichas hay en cada lugar (índice del valor, en el orden en que se pusieron): se sacan de a una.</summary>
        internal readonly Dictionary<RouletteBet, List<int>> chips = new Dictionary<RouletteBet, List<int>>();

        public RouletteState(float bettingSeconds, int chipKinds = 5)
        {
            Countdown = bettingSeconds;
            Pending = new int[chipKinds < 1 ? 1 : chipKinds];
        }

        /// <summary>Lo apostado en esta tirada, en $ (las fichas ya salieron de la mochila).</summary>
        public IReadOnlyDictionary<RouletteBet, int> Bets => bets;

        public int Total
        {
            get
            {
                int total = 0;
                foreach (int amount in bets.Values) total += amount;
                return total;
            }
        }

        public RoulettePhase Phase { get; internal set; }
        /// <summary>Se puede apostar.</summary>
        public bool Open => Phase == RoulettePhase.Betting;
        /// <summary>Las apuestas están cerradas y la rueda gira.</summary>
        public bool Spinning => Phase == RoulettePhase.Spinning;
        /// <summary>s que faltan para que termine la parte de la tirada en curso.</summary>
        public float Countdown { get; internal set; }
        /// <summary>Cuántas tiradas van.</summary>
        public int Round { get; internal set; }
        /// <summary>El número que sale (se sabe al cerrar las apuestas; se paga cuando para). −1 si todavía no hubo tirada.</summary>
        public int Number { get; internal set; } = -1;
        /// <summary>Lo que se jugó en la tirada en curso o la última.</summary>
        public int Stake { get; internal set; }
        /// <summary>Lo que pagó la última tirada en fichas (incluye lo apostado en las que ganaron; 0 si perdió todo).</summary>
        public int Payout { get; internal set; }
        /// <summary>Ya hubo al menos una tirada pagada (se muestra el último número).</summary>
        public bool Settled { get; internal set; }
        /// <summary>Fichas ganadas que no entraron en la mochila, por valor: quedan en la mesa hasta que se retiren.</summary>
        public int[] Pending { get; }

        public int Amount(RouletteBet bet) => bets.TryGetValue(bet, out int amount) ? amount : 0;

        /// <summary>La ficha de más valor puesta en ese lugar (para dibujarla con su color); −1 si no hay.</summary>
        public int TopChip(RouletteBet bet)
        {
            if (!chips.TryGetValue(bet, out List<int> list) || list.Count == 0) return -1;
            int top = list[0];
            foreach (int chip in list) if (chip > top) top = chip;
            return top;
        }

        public bool HasPending
        {
            get
            {
                foreach (int n in Pending) if (n > 0) return true;
                return false;
            }
        }
    }
}
