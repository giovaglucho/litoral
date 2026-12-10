namespace Litoral.Net
{
    /// <summary>Primer byte de cada mensaje.</summary>
    public enum MessageType : byte
    {
        /// <summary>Servidor → cliente (confiable): tu número de jugador y dónde aparecés.</summary>
        Welcome = 1,

        /// <summary>Servidor → cliente (secuenciado): cómo están todos los personajes en un tick.</summary>
        Snapshot = 2,

        /// <summary>Cliente → servidor (no confiable, redundante): lo que mandó el jugador en los últimos ticks.</summary>
        Inputs = 3,

        /// <summary>Servidor → cliente (confiable): quiénes están en la partida (número y nombre).</summary>
        Roster = 4,

        /// <summary>Servidor → cliente (confiable): un aviso para todos ("Juan entró a la partida").</summary>
        Notice = 5,

        /// <summary>F2 parte C: el golpe chico (lo compartido, la mochila propia y, al que roba, lo privado y los avisos).</summary>
        Heist = 6,

        /// <summary>F2 parte C: el cliente pide mover un objeto o cerrar el mueble.</summary>
        HeistRequest = 7,

        /// <summary>F3 parte B: el cliente pide algo en la mesa de entradas de la comisaría (anotarse, terminar, cobrar).</summary>
        PoliceRequest = 8,

        /// <summary>F3 parte B: el turno propio, el cupo, la respuesta de la mesa y, a los policías, las marcas y el registro.</summary>
        Police = 9,

        /// <summary>F3 parte C: lo del arresto de cada uno (lo que hace con otro, lo que le hacen, la entrega y las novedades).</summary>
        Arrest = 10,

        /// <summary>F3 parte D: el cliente informa su saldo, ofrece coima o la contesta (tipo y monto).</summary>
        ArrestRequest = 11,

        /// <summary>F3 parte E: la fama, el grupo (quiénes, invitaciones) y lo que le queda a la visita antes del rastrillaje.</summary>
        Crew = 12,

        /// <summary>F3 parte E: el cliente invita a alguien al grupo, contesta una invitación o deja el grupo.</summary>
        CrewRequest = 13,
    }
}
