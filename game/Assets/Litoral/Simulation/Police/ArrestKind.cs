namespace Litoral.Simulation.Police
{
    /// <summary>F3 parte C: qué se hace manteniendo E al lado de otro jugador.</summary>
    public enum ArrestKind : byte
    {
        None = 0,
        /// <summary>Un policía esposa a un ladrón rendido o en el piso (corto).</summary>
        Cuff = 1,
        /// <summary>Un policía reduce a un ladrón que no se rindió: pegado, más largo; si se aleja, se corta.</summary>
        Reduce = 2,
        /// <summary>Un ladrón le corta el arresto a otro que está esposado esperando la entrega.</summary>
        Cut = 3,
    }
}
