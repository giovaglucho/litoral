namespace Litoral.Simulation.Parador
{
    /// <summary>En qué parte de la tirada está la mesa.</summary>
    public enum RoulettePhase
    {
        /// <summary>Apuestas abiertas, con cuenta regresiva.</summary>
        Betting,
        /// <summary>"No va más": la rueda gira.</summary>
        Spinning,
        /// <summary>Paró: se marca el número y se paga; después el tablero queda limpio.</summary>
        Result,
    }
}
