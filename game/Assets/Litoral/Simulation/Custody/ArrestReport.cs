namespace Litoral.Simulation.Custody
{
    /// <summary>El parte: qué perdió y por qué (GDD §6).</summary>
    public sealed class ArrestReport
    {
        public ArrestReason Reason;
        /// <summary>Plata en efectivo que llevaba encima.</summary>
        public int LostCash;
        /// <summary>Cuántos objetos llevaba en la mochila.</summary>
        public int LostItems;
        /// <summary>Lo que valía todo lo que llevaba (plata y objetos).</summary>
        public int LostValue;
        /// <summary>Fama antes y después.</summary>
        public int FameBefore;
        public int FameAfter;
        /// <summary>Se rindió: conserva el equipo (GDD §6).</summary>
        public bool KeptEquipment;
        /// <summary>Medidas de la mochila comprada que conservó o que perdió (0 si llevaba la de arranque).</summary>
        public int BagWidth;
        public int BagHeight;
        /// <summary>F3 parte C: el policía que lo arrestó (vacío si no se sabe).</summary>
        public string Officer = "";
    }
}
