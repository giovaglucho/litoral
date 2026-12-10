namespace Litoral.Simulation.Custody
{
    /// <summary>Por qué terminó así (sale en el parte).</summary>
    public enum ArrestReason
    {
        /// <summary>Lo alcanzó un policía mientras escapaba.</summary>
        Caught,
        /// <summary>Se rindió y lo esposaron.</summary>
        Surrendered,
        /// <summary>Estaba en el piso y lo esposaron.</summary>
        CuffedWhileDowned,
        /// <summary>Se le terminó el contador en el piso.</summary>
        Fell,
        /// <summary>F3 parte E: se le terminó la visita y lo agarró el rastrillaje.</summary>
        Sweep,
    }
}
