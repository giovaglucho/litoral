namespace Litoral.Simulation.Fame
{
    /// <summary>Cosas que pasaron con la fama en un tick. Se limpian cada tick.</summary>
    public enum FameEvent
    {
        LevelUp,
        /// <summary>Volvió al nivel de arranque (dejó de ser ladrón o lo arrestaron).</summary>
        Reset,
        EscapeBonus,
    }
}
