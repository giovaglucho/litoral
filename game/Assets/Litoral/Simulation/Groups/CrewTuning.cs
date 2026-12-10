namespace Litoral.Simulation.Groups
{
    /// <summary>F3 parte E: números de los grupos y de la visita (vienen de los datos de la fama, no del código).</summary>
    public sealed class CrewTuning
    {
        /// <summary>Cuántos juegan juntos como mucho (GDD: grupos de 3).</summary>
        public int MaxSize = 3;

        /// <summary>A cuántos metros hay que estar para invitar a alguien.</summary>
        public float InviteDistance = 3f;

        /// <summary>Cuánto dura una invitación sin contestar.</summary>
        public float InviteSeconds = 15f;

        /// <summary>Lo que dura la visita a la Ciudad hasta el rastrillaje (GDD C1: 40 min).</summary>
        public float VisitSeconds = 2400f;

        /// <summary>Desde cuánto antes del rastrillaje se avisa "salí de la Ciudad".</summary>
        public float VisitWarnSeconds = 300f;
    }
}
