namespace Litoral.Simulation.Parador
{
    public enum TravelEvent
    {
        None,
        /// <summary>A mitad de la carga: es el momento de mover al jugador (la pantalla está tapada).</summary>
        Teleport,
        /// <summary>Terminó la carga: se destapa la pantalla.</summary>
        Arrived,
    }
}
