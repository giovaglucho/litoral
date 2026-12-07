namespace Litoral.Simulation.Robbery
{
    /// <summary>Estado del panel de alarma de un local.</summary>
    public enum AlarmState
    {
        /// <summary>Activa: si alguien entra a la fuerza, empieza la cuenta regresiva.</summary>
        Armed,
        /// <summary>Alguien entró: suena cuando la cuenta llega a cero (todavía se puede apagar en el panel).</summary>
        Countdown,
        /// <summary>Sonando: la policía ya fue avisada.</summary>
        Ringing,
        /// <summary>Manipulada en el panel de afuera: no suena.</summary>
        Disabled,
    }
}