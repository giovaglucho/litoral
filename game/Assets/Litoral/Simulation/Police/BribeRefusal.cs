namespace Litoral.Simulation.Police
{
    /// <summary>F3 parte D: por qué no vale una oferta de coima.</summary>
    public enum BribeRefusal
    {
        None,
        /// <summary>Solo ofrece coima el que está esposado esperando la entrega.</summary>
        NotDetained,
        /// <summary>El monto tiene que ser de a un escalón (de a $ 10.000) y no pasar el máximo.</summary>
        BadAmount,
        /// <summary>No le alcanza la cuenta del banco.</summary>
        NoFunds,
        /// <summary>Ya hay una oferta esperando respuesta.</summary>
        Pending,
        /// <summary>Ya usó las ofertas de este arresto.</summary>
        NoOffersLeft,
        /// <summary>La segunda oferta tiene que ser mayor que la primera.</summary>
        NotHigher,
    }
}
