namespace Litoral.Simulation.Custody
{
    /// <summary>En qué situación está el jugador frente a la ley (GDD §6 y §7).</summary>
    public enum CustodyStatus
    {
        /// <summary>Se mueve normalmente.</summary>
        Free,
        /// <summary>Manos arriba: no se mueve, no lo dañan y lo pueden esposar.</summary>
        Surrendered,
        /// <summary>En el piso con un contador: lo levantan, se rinde o cae.</summary>
        Downed,
        /// <summary>Esposado: ve el parte y elige dónde reaparecer.</summary>
        Cuffed,
        /// <summary>Cayó: ve el parte y elige dónde reaparecer.</summary>
        Fallen,
    }
}
