namespace Litoral.Simulation.Fencing
{
    /// <summary>Cosas que pasaron en un tick del reducidor. Se limpian cada tick.</summary>
    public enum FenceEvent
    {
        TradeOpened,
        TradeClosed,
        Sold,
        CollectStarted,
        CollectCancelled,
        Collected,
        /// <summary>Quiso juntar la plata pero no le entra nada en la mochila.</summary>
        NoRoom,
        Relocated,
    }
}
