namespace Litoral.Simulation.Banking
{
    /// <summary>Por qué el banco no hace lo que se pidió.</summary>
    public enum BankRefusal
    {
        None,
        /// <summary>La cuenta se abre solo como vecino (a cara descubierta).</summary>
        NotNeighbor,
        /// <summary>No lleva encima el costo de apertura en efectivo.</summary>
        NotEnoughCash,
        AlreadyOpen,
        /// <summary>El cajero necesita una cuenta.</summary>
        NoAccount,
        /// <summary>La cuenta está en cero (se carga lavando).</summary>
        NoBalance,
        /// <summary>La plata no entra en la mochila (es un objeto de la grilla).</summary>
        NoRoom,
    }
}
