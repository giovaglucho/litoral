namespace Litoral.Simulation.Inventory
{
    /// <summary>Un objeto robado: nombre para mostrar, lo que vale y cuántas celdas ocupa en la grilla.</summary>
    public readonly struct LootItem
    {
        public LootItem(string name, int value, int width = 1, int height = 1)
        {
            Name = name;
            Value = value;
            Width = width < 1 ? 1 : width;
            Height = height < 1 ? 1 : height;
        }

        public string Name { get; }
        public int Value { get; }
        public int Width { get; }
        public int Height { get; }
    }
}
