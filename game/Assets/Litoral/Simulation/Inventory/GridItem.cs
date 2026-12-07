namespace Litoral.Simulation.Inventory
{
    /// <summary>Un objeto puesto en una grilla: dónde está (celda de arriba a la izquierda) y si está girado.</summary>
    public sealed class GridItem
    {
        public GridItem(LootItem item, int x, int y, bool rotated)
        {
            Item = item;
            X = x;
            Y = y;
            Rotated = rotated;
        }

        public LootItem Item { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool Rotated { get; internal set; }

        public int Width => Rotated ? Item.Height : Item.Width;
        public int Height => Rotated ? Item.Width : Item.Height;

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
    }
}
