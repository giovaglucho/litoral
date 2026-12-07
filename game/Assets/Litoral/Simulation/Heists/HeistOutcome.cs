namespace Litoral.Simulation.Heists
{
    public enum HeistOutcome
    {
        InProgress,
        /// <summary>El ladrón se alejó del local sin que lo alcancen.</summary>
        Escaped,
        /// <summary>El policía lo alcanzó: pierde lo que llevaba encima.</summary>
        Arrested,
    }
}
