namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué no se puede apostar o tirar.</summary>
    public enum RouletteRefusal
    {
        None,
        /// <summary>Se pasa del tope por tiro.</summary>
        OverLimit,
        /// <summary>No alcanza el efectivo encima.</summary>
        NoCash,
        /// <summary>No hay nada apostado.</summary>
        NoBets,
        /// <summary>La rueda está girando.</summary>
        Spinning,
        InvalidBet,
    }
}
