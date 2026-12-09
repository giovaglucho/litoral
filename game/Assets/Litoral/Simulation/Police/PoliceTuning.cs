namespace Litoral.Simulation.Police
{
    /// <summary>Números de diseño del turno de policía (GDD §4, B10). Vienen de un asset; acá no hay valores fijos.</summary>
    public sealed class PoliceTuning
    {
        /// <summary>Cupo de policías de turno a la vez en la Ciudad (el género: 4).</summary>
        public int Slots;

        /// <summary>m: a cuánto de la mesa de entradas se puede anotar o terminar el turno.</summary>
        public float DeskDistance;

        /// <summary>Tamaño del bolso de la fuerza que se lleva durante el turno (para lo secuestrado).</summary>
        public int BagWidth;
        public int BagHeight;

        /// <summary>Tope de lo que se cobra por turno.</summary>
        public int ShiftCap;

        /// <summary>Minutos que una marca de alarma queda en el mapa de la policía.</summary>
        public float AlarmMarkMinutes;
    }
}
