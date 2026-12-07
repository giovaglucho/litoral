namespace Litoral.Simulation.Robbery
{
    public enum EmployeeState
    {
        /// <summary>Atendiendo; si un ladrón entra y no lo controla a tiempo, avisa.</summary>
        Calm,
        /// <summary>Apuntado: levanta las manos y no avisa.</summary>
        HandsUp,
        /// <summary>Apretó el botón de pánico: la policía está avisada.</summary>
        Alerted,
    }
}