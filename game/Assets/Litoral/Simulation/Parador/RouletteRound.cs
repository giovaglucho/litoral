namespace Litoral.Simulation.Parador
{
    /// <summary>Qué pasó en la mesa en un tick.</summary>
    public enum RouletteRound
    {
        None,
        /// <summary>Se cerraron las apuestas y empezó a girar.</summary>
        BetsClosed,
        /// <summary>Paró la rueda y pagó.</summary>
        Paid,
        /// <summary>Se limpió el tablero y se abrieron las apuestas de la tirada siguiente.</summary>
        Opened,
    }
}
