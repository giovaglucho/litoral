namespace Litoral.Simulation.Heists
{
    /// <summary>Un objeto robado (nombre para mostrar y lo que vale).</summary>
    public readonly struct LootItem
    {
        public LootItem(string name, int value)
        {
            Name = name;
            Value = value;
        }

        public string Name { get; }
        public int Value { get; }
    }
}
