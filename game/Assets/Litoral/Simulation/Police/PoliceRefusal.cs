namespace Litoral.Simulation.Police
{
    /// <summary>Por qué la mesa de entradas no hace lo que se pidió.</summary>
    public enum PoliceRefusal
    {
        None,
        /// <summary>Lejos de la mesa de entradas.</summary>
        TooFar,
        /// <summary>Solo se anota un vecino (a cara descubierta, en la Ciudad).</summary>
        NotNeighbor,
        /// <summary>Ya están todos los cupos.</summary>
        Full,
        /// <summary>Quedó sin cobrar el turno anterior.</summary>
        Unpaid,
        /// <summary>Para terminar el turno hay que estar de turno.</summary>
        NotOnDuty,
        /// <summary>No tiene nada para cobrar.</summary>
        NothingToCollect,
        /// <summary>La plata no entra en la mochila.</summary>
        NoRoom,
        /// <summary>F3 parte D: la Ciudad no está pidiendo refuerzos.</summary>
        NoCall,
        /// <summary>F3 parte D: lejos del poste de la barrera.</summary>
        BarrierFar,
        /// <summary>F3 parte D: la barrera ya está baja o hay que esperar para volver a bajarla.</summary>
        BarrierWait,
    }
}
