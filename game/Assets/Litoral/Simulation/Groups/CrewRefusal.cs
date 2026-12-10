namespace Litoral.Simulation.Groups
{
    /// <summary>F3 parte E: por qué no se pudo invitar, aceptar o dejar el grupo.</summary>
    public enum CrewRefusal : byte
    {
        None = 0,
        /// <summary>No hay a quién (o es uno mismo).</summary>
        NoOne,
        /// <summary>Está lejos.</summary>
        TooFar,
        /// <summary>Tiene otro rol (vecino con ladrón) o es policía: la policía juega sola por ahora.</summary>
        OtherRole,
        /// <summary>El otro ya está en un grupo.</summary>
        HasGroup,
        /// <summary>El grupo ya está completo.</summary>
        Full,
        /// <summary>El otro ya tiene una invitación esperando.</summary>
        Pending,
        /// <summary>No hay invitación para contestar (o se venció).</summary>
        NoInvite,
        /// <summary>No está en un grupo.</summary>
        NoGroup,
    }
}
