namespace Litoral.Simulation.Trash
{
    public enum TrashEvent
    {
        Opened,
        Closed,
        /// <summary>Se reveló un lugar (con algo adentro).</summary>
        Revealed,
        /// <summary>Se reveló efectivo: pasó a la plata encima (ver <see cref="TrashState.LastCash"/>).</summary>
        CashFound,
        /// <summary>Terminó de revisar: ya no queda nada tapado.</summary>
        Searched,
        PackageOpened,
        Refilled,
    }
}
