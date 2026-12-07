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
        /// <summary>Por la fama apareció un objeto extra en el mueble.</summary>
        BonusLoot,
        /// <summary>Se abrió la grilla de un mueble (para pasar cosas a la mochila).</summary>
        ContainerOpened,
        ContainerClosed,
        CaseSmashed,
        PoliceDispatched,
        PoliceArrived,
        Escaped,
        Arrested,
        ShopReopened,
    }
}
