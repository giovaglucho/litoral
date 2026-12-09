namespace Litoral.Net
{
    /// <summary>F3 parte B: lo que se pide en la mesa de entradas de la comisaría.</summary>
    public enum PoliceRequestKind : byte
    {
        None = 0,
        /// <summary>Anotarse de policía (como vecino, si hay cupo).</summary>
        SignUp = 1,
        /// <summary>Terminar el turno, devolver el equipo y cobrar.</summary>
        EndShift = 2,
        /// <summary>Cobrar lo que quedó pendiente.</summary>
        Collect = 3,
        /// <summary>F3 parte D: responder el llamado de refuerzo (desde donde esté).</summary>
        Reinforce = 4,
        /// <summary>F3 parte D: bajar la barrera del Paso (al lado del poste).</summary>
        Barrier = 5,
    }
}
