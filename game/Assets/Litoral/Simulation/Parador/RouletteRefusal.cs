namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué la mesa no hizo lo que se pidió.</summary>
    public enum RouletteRefusal
    {
        None,
        /// <summary>No alcanza el efectivo encima (para comprar fichas).</summary>
        NoCash,
        /// <summary>No va más: la rueda gira o se está pagando.</summary>
        Closed,
        InvalidBet,
        /// <summary>No tiene fichas de ese valor (para apostar o para venderlas).</summary>
        NoChips,
        /// <summary>Pasaría el tope de un lugar del tablero.</summary>
        OverLimit,
        /// <summary>No entra en la mochila.</summary>
        NoRoom,
    }
}
