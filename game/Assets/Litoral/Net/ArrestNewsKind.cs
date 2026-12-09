namespace Litoral.Net
{
    /// <summary>F3 parte C: qué le pasó a un jugador con el arresto (cada uno ve lo suyo).</summary>
    public enum ArrestNewsKind : byte
    {
        /// <summary>Policía: gritó "¡rendite!" (Amount: cuántos ladrones lo escucharon).</summary>
        OrderGiven = 1,
        /// <summary>Ladrón: un policía (Other) le ordenó rendirse.</summary>
        OrderReceived = 2,
        /// <summary>Policía: esposó a Other (falta la entrega).</summary>
        DetainedSomeone = 3,
        /// <summary>Ladrón: lo esposó Other (espera la entrega).</summary>
        Detained = 4,
        /// <summary>Policía: entregó a Other y cobró Amount (Bonus: con el "¡rendite!").</summary>
        ArrestPaid = 5,
        /// <summary>Ladrón: cayó preso; Report trae el parte.</summary>
        Arrested = 6,
        /// <summary>Ladrón: Other le cortó el arresto.</summary>
        CutFree = 7,
        /// <summary>Ladrón: le cortó el arresto a Other.</summary>
        CutDone = 8,
        /// <summary>Policía: Other2 le cortó el arresto de Other.</summary>
        CutLost = 9,
        /// <summary>Policía: se le escapó Other mientras lo reducía.</summary>
        Escaped = 10,
        /// <summary>Ladrón: se le escapó a un policía (Other) que lo reducía.</summary>
        GotAway = 11,
        /// <summary>Ladrón: Other aceptó la coima de Amount (sale de la cuenta); queda libre con todo.</summary>
        BribePaid = 12,
        /// <summary>Policía: aceptó la coima de Amount de Other (se suma al turno).</summary>
        BribeTaken = 13,
        /// <summary>Ladrón: Other rechazó la coima (Bonus: no contestó a tiempo).</summary>
        BribeRejected = 14,
        /// <summary>Policía: Other le ofreció Amount de coima.</summary>
        BribeOffered = 15,
    }
}
