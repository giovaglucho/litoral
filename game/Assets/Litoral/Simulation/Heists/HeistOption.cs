namespace Litoral.Simulation.Heists
{
    /// <summary>Una acción del menú junto al objeto.</summary>
    public readonly struct HeistOption
    {
        public HeistOption(HeistAction action, BlockReason blocked)
        {
            Action = action;
            Blocked = blocked;
        }

        public HeistAction Action { get; }
        public BlockReason Blocked { get; }
        public bool Enabled => Blocked == BlockReason.None;
    }
}
