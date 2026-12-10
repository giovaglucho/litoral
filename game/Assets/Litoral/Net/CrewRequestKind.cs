namespace Litoral.Net
{
    /// <summary>F3 parte E: lo que una ventana pide del grupo.</summary>
    public enum CrewRequestKind : byte
    {
        None = 0,
        /// <summary>Invitar al grupo a otro jugador (va el número).</summary>
        Invite = 1,
        /// <summary>Aceptar la invitación que tiene.</summary>
        Accept = 2,
        /// <summary>Rechazarla.</summary>
        Reject = 3,
        /// <summary>Dejar el grupo.</summary>
        Leave = 4,
    }
}
