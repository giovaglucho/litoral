namespace Litoral.Simulation.Roles
{
    /// <summary>Lo que pasó con el rol o el pasamontañas en un paso de la simulación.</summary>
    public enum RoleEvent
    {
        None,
        BecameNeighbor,
        BecameRobber,

        /// <summary>Salió de la Ciudad: se terminan los roles (y con eso, el ser ladrón).</summary>
        RoleCleared,
        MaskStarted,
        MaskCancelled,
        MaskOn,

        /// <summary>Se sacó el pasamontañas; si era ladrón en la Ciudad, lo sigue siendo.</summary>
        MaskOff,
        /// <summary>F3 parte B: se anotó de policía en la comisaría.</summary>
        BecamePolice,
        /// <summary>F3 parte B: terminó el turno de policía (vuelve a ser vecino).</summary>
        PoliceShiftEnded,
    }
}
