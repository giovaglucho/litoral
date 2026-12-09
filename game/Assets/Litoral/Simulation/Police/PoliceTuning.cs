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

        // F3 parte C: el arresto (GDD §4 "Intervenir" y "Pagos del policía").

        /// <summary>m: a cuánto (de centro a centro) se puede esposar, reducir o cortar un arresto.</summary>
        public float ReachDistance;

        /// <summary>Segundos manteniendo E para esposar a un rendido o a uno en el piso.</summary>
        public float CuffSeconds;

        /// <summary>Segundos manteniendo E, pegado, para reducir a uno que no se rindió (más largo; si se aleja, se corta).</summary>
        public float ReduceSeconds;

        /// <summary>Segundos que el esposado espera que lo entreguen (mientras, otro ladrón le puede cortar el arresto).</summary>
        public float HandoverSeconds;

        /// <summary>Segundos manteniendo E, al lado del esposado, para cortarle el arresto.</summary>
        public float CutSeconds;

        /// <summary>"¡Rendite!": a cuántos metros lo escucha un ladrón, cuánto dura y cuánto suma al pago del arresto.</summary>
        public float OrderRange;
        public float OrderSeconds;
        public float OrderBonus;

        /// <summary>Segundos entre dos "¡rendite!" del mismo policía.</summary>
        public float OrderCooldown;

        /// <summary>Lo que paga un arresto: un valor al azar entre estos dos (redondeado a 100).</summary>
        public int ArrestPayMin;
        public int ArrestPayMax;

        /// <summary>Lo que paga secuestrar la mochila de un ladrón (si llevaba algo).</summary>
        public int SeizePay;
    }
}
