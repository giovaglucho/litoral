namespace Litoral.Simulation.Missions
{
    /// <summary>Cosas que pasaron en un tick de la misión. Se limpian cada tick.</summary>
    public enum MissionEvent
    {
        StepCompleted,
        Completed,
        Skipped,
        Restarted,
    }
}
