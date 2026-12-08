namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Un objeto puesto en una grilla: dónde está (celda de arriba a la izquierda), si está girado
    /// y cuántos hay en la pila (1 si no se apila).
    /// </summary>
    public sealed class GridItem
    {
        public GridItem(LootItem item, int x, int y, bool rotated, int count = 1)
        {
            Item = item;
            X = x;
            Y = y;
            Rotated = rotated;
            Count = count < 1 ? 1 : count;
        }

        public LootItem Item { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool Rotated { get; internal set; }
        public int Count { get; internal set; }

        /// <summary>Lo que vale la pila entera.</summary>
        public int Value => Item.Value * Count;

        /// <summary>Cuántos más entran en esta pila.</summary>
        public int Room => Item.StackLimit - Count;

        public int Width => Rotated ? Item.Height : Item.Width;
        public int Height => Rotated ? Item.Width : Item.Height;

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

        /// <summary>Se puede sumar a esta pila (mismo objeto y queda lugar).</summary>
        public bool CanStack(LootItem other) => Item.Stacks && Item.Name == other.Name && Room > 0;
    }
}
