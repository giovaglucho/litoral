namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué no se puede apostar.</summary>
    public enum RouletteRefusal
    {
        None,
        /// <summary>No alcanza el efectivo encima.</summary>
        NoCash,
        /// <summary>Las apuestas están cerradas: la rueda está girando.</summary>
        Closed,
        InvalidBet,
    }
}
