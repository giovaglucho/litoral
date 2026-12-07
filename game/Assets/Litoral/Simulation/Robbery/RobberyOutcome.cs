namespace Litoral.Simulation.Robbery
{
    public enum RobberyOutcome
    {
        InProgress,
        /// <summary>El ladrón se alejó con el botín sin que lo alcancen.</summary>
        Escaped,
        /// <summary>El policía lo alcanzó: pierde el botín.</summary>
        Arrested,
    }
}