namespace Litoral.Simulation.Banking
{
    /// <summary>Cosas que pasaron en un tick del banco. Se limpian cada tick.</summary>
    public enum BankEvent
    {
        /// <summary>Tocó E en la ventanilla: el empleado pregunta si está seguro.</summary>
        ConfirmAsked,
        /// <summary>Se fue de la ventanilla o dejó pasar el tiempo sin confirmar: no se cobró nada.</summary>
        ConfirmCancelled,
        /// <summary>Confirmó: pagó el costo y la cuenta quedó abierta, en cero.</summary>
        AccountOpened,
        WithdrawStarted,
        WithdrawCancelled,
        Withdrawn,
        /// <summary>Pidió algo que no se puede; el motivo queda en <see cref="BankState.Refusal"/>.</summary>
        Refused,
    }
}
