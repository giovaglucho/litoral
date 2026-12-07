namespace Litoral.Simulation.Robbery
{
    public enum PoliceState
    {
        /// <summary>Nadie avisó.</summary>
        None,
        /// <summary>Avisada: el patrullero está en camino.</summary>
        Dispatched,
        /// <summary>El policía llegó y persigue al ladrón.</summary>
        OnScene,
    }
}