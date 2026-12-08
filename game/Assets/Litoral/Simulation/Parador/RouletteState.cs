using System.Collections.Generic;

namespace Litoral.Simulation.Parador
{
    /// <summary>La mesa de ruleta: lo apostado, el tiro en curso y el último resultado.</summary>
    public sealed class RouletteState
    {
        internal readonly Dictionary<RouletteBet, int> bets = new Dictionary<RouletteBet, int>();
        internal readonly Dictionary<RouletteBet, int> staked = new Dictionary<RouletteBet, int>();

        /// <summary>Lo apostado en el tablero (queda puesto después de cada tiro, para repetir).</summary>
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

        public bool Spinning { get; internal set; }
        public float Elapsed { get; internal set; }
        /// <summary>El número que sale (se sabe al tirar; se paga al terminar de girar). −1 si todavía no hubo tiro.</summary>
        public int Number { get; internal set; } = -1;
        /// <summary>Lo que se jugó en el tiro en curso o el último.</summary>
        public int Stake { get; internal set; }
        /// <summary>Lo que pagó el último tiro (incluye lo apostado en las que ganaron; 0 si perdió todo).</summary>
        public int Payout { get; internal set; }
        /// <summary>Ya terminó de girar y se pagó el último tiro.</summary>
        public bool Settled { get; internal set; }

        public int Amount(RouletteBet bet) => bets.TryGetValue(bet, out int amount) ? amount : 0;
    }
}
