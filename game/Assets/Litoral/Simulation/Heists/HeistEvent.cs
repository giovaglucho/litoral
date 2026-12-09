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
        /// <summary>Un objeto terminó de pasar del mueble a la mochila.</summary>
        ItemTaken,
        /// <summary>Se destapó una cosa del mueble abierto.</summary>
        ItemRevealed,
        /// <summary>Pasó efectivo del mueble a la mochila (se suma a la plata encima).</summary>
        CashTaken,
        /// <summary>Se rompió la caja registradora (ruido: dispara la alarma).</summary>
        RegisterBroken,
        /// <summary>Se gastó una ganzúa (puerta o caja abierta sin romper).</summary>
        LockpickUsed,
    }
}
