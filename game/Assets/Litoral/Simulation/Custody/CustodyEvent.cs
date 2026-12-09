namespace Litoral.Simulation.Custody
{
    public enum CustodyEvent
    {
        Surrendered,
        HandsDown,
        Downed,
        Revived,
        Cuffed,
        Fell,
        Respawned,
        /// <summary>F3 parte C: lo esposaron y espera que lo entreguen.</summary>
        Detained,
        /// <summary>F3 parte C: otro ladrón le cortó el arresto.</summary>
        Released,
        /// <summary>F3 parte C: terminó la demora: quien escucha arma el parte y llama a Cuff.</summary>
        HandoverDue,
    }
}
