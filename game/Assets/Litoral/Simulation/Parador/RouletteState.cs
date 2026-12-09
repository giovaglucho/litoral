using System.Collections.Generic;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// La mesa de ruleta, que gira sola por tiradas: apuestas abiertas con cuenta regresiva, después gira y paga, y el
    /// tablero queda limpio para la tirada siguiente.
    /// </summary>
    public sealed class RouletteState
    {
        internal readonly Dictionary<RouletteBet, int> bets = new Dictionary<RouletteBet, int>();

        public RouletteState(float bettingSeconds)
        {
            Countdown = bettingSeconds;
        }

        /// <summary>Lo apostado en esta tirada (las fichas ya salieron del efectivo encima).</summary>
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

        /// <summary>Las apuestas están cerradas y la rueda gira.</summary>
        public bool Spinning { get; internal set; }
        /// <summary>s que faltan para que se cierren las apuestas (o, girando, para que pare la rueda).</summary>
        public float Countdown { get; internal set; }
        /// <summary>Cuántas tiradas van.</summary>
        public int Round { get; internal set; }
        /// <summary>El número que sale (se sabe al cerrar las apuestas; se paga cuando para). −1 si todavía no hubo tirada.</summary>
        public int Number { get; internal set; } = -1;
        /// <summary>Lo que se jugó en la tirada en curso o la última.</summary>
        public int Stake { get; internal set; }
        /// <summary>Lo que pagó la última tirada (incluye lo apostado en las que ganaron; 0 si perdió todo).</summary>
        public int Payout { get; internal set; }
        /// <summary>Ya hubo al menos una tirada pagada (se muestra el último número).</summary>
        public bool Settled { get; internal set; }

        public int Amount(RouletteBet bet) => bets.TryGetValue(bet, out int amount) ? amount : 0;
    }
}
