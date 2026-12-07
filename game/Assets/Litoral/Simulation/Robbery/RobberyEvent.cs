namespace Litoral.Simulation.Robbery
{
    /// <summary>Cosas que pasaron en un tick (para avisos, sonidos y animaciones). Se limpian cada tick.</summary>
    public enum RobberyEvent
    {
        PanelTampered,
        AlarmCountdownStarted,
        AlarmRinging,
        EmployeeHandsUp,
        EmployeeAlerted,
        RegisterOpened,
        ActionCancelled,
        PoliceDispatched,
        PoliceArrived,
        Escaped,
        Arrested,
    }
}