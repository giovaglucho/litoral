namespace Litoral.Simulation.Parador
{
    /// <summary>Lo que pasó en la mesa en un tick.</summary>
    public enum RouletteRound
    {
        None,
        /// <summary>Se cerraron las apuestas y empezó a girar.</summary>
        BetsClosed,
        /// <summary>Paró la rueda: se pagó y el tablero quedó limpio.</summary>
        Paid,
    }
}
