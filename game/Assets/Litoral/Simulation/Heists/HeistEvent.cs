namespace Litoral.Simulation.Heists
{
    /// <summary>Cosas que pasaron en un tick (para avisos, sonidos y animaciones). Se limpian cada tick.</summary>
    public enum HeistEvent
    {
        HeistStarted,
        ActionStarted,
        ActionCancelled,
        PanelTampered,
        PanelSmashed,
        NeighborCalled,
        DoorForced,
        DoorPicked,
        DoorOpened,
        AlarmCountdownStarted,
        AlarmRinging,
        EmployeeHandsUp,
        EmployeeAlerted,
        CustomerDown,
        CustomerFled,
        CustomerStopped,
        CustomerEscaped,
        KeyObtained,
        LootTaken,
        CaseSmashed,
        PoliceDispatched,
        PoliceArrived,
        Escaped,
        Arrested,
        ShopReopened,
    }
}
