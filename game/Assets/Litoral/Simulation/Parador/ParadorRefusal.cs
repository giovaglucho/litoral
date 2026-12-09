namespace Litoral.Simulation.Parador
{
    /// <summary>Por qué el escondite no hacen lo que se pidió.</summary>
    public enum ParadorRefusal
    {
        None,
        /// <summary>No hay efectivo encima.</summary>
        NoCash,
        /// <summary>El monto pedido no sirve (cero o negativo).</summary>
        InvalidAmount,
        /// <summary>El escondite está lleno.</summary>
        StashFull,
        /// <summary>El escondite está vacío.</summary>
        StashEmpty,
        /// <summary>La plata no entra en la mochila.</summary>
        NoRoom,
    }
}
