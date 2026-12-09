namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué no se puede comprar algo en el mercado negro.</summary>
    public enum MarketRefusal
    {
        None,
        /// <summary>No alcanza el efectivo encima (se paga en efectivo).</summary>
        NoCash,
        /// <summary>Ya lo tenés.</summary>
        Owned,
        /// <summary>Ya tenés una mochila igual o más grande.</summary>
        Smaller,
        /// <summary>No entra en la mochila (lo que se compra como objeto va ahí).</summary>
        NoRoom,
    }
}
