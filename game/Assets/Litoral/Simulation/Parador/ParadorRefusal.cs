namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué Cacho o el escondite no hacen lo que se pidió.</summary>
    public enum ParadorRefusal
    {
        None,
        /// <summary>Lavar necesita una cuenta abierta en el Banco Ribereño (se abre como vecino).</summary>
        NoAccount,
        /// <summary>No hay efectivo encima.</summary>
        NoCash,
        /// <summary>El monto pedido no sirve (cero o negativo).</summary>
        InvalidAmount,
        /// <summary>El escondite está lleno.</summary>
        StashFull,
        /// <summary>El escondite está vacío.</summary>
        StashEmpty,
    }
}
