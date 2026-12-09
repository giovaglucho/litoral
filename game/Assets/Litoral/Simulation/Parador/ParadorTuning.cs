namespace Litoral.Simulation.Parador
{
    /// <summary>Números del Parador (H3.2). Salen de los datos de diseño (ParadorSettings).</summary>
    public sealed class ParadorTuning
    {
        /// <summary>$ que entran en el escondite (solo plata).</summary>
        public int StashCapacity;

        /// <summary>s que dura el viaje entre la Ciudad y el Parador (la pantalla de carga).</summary>
        public float TravelSeconds;

        /// <summary>m de Cacho, de la computadora o de la mesa para usarlos.</summary>
        public float InteractDistance;
    }
}
