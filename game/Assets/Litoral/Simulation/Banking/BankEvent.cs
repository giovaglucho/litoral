namespace Litoral.Simulation.Banking
{
    /// <summary>Cosas que pasaron en un tick del banco. Se limpian cada tick.</summary>
    public enum BankEvent
    {
        OpenStarted,
        OpenCancelled,
        AccountOpened,
        WithdrawStarted,
        WithdrawCancelled,
        Withdrawn,
        /// <summary>Pidió algo que no se puede; el motivo queda en <see cref="BankState.Refusal"/>.</summary>
        Refused,
    }
}
