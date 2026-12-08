namespace Litoral.Simulation.Parador
{
    /// <summary>Un viaje en curso (la pantalla de carga entre la Ciudad y el Parador).</summary>
    public sealed class TravelState
    {
        public bool Active { get; internal set; }
        public TravelDestination Destination { get; internal set; }
        public float Elapsed { get; internal set; }
        public float Duration { get; internal set; }
        public bool Teleported { get; internal set; }

        /// <summary>0 al salir, 1 al llegar.</summary>
        public float Progress => Duration > 0f ? (Elapsed < Duration ? Elapsed / Duration : 1f) : 1f;
    }
}
