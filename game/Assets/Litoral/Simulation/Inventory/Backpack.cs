namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Lo que lleva encima el ladrón: una mochila en grilla. La plata sucia es un objeto más de la grilla (sesión 19, como en
    /// el género): pilas de una casilla de hasta $ 25.000 (<see cref="LootItem.Money"/>), que ocupan lugar.
    /// Lo de adentro se pierde entero si lo arrestan (GDD §6). La mochila en sí es equipo: si la compró más grande, la
    /// conserva si se rindió y vuelve a la de arranque si no (<see cref="LoseEquipment"/>).
    /// </summary>
    public sealed class Backpack
    {
        public Backpack(int width, int height)
        {
            Grid = new GridInventory(width, height);
            StartWidth = Grid.Width;
            StartHeight = Grid.Height;
        }

        /// <summary>Medidas de la mochila de arranque (la que se tiene sin comprar nada).</summary>
        public int StartWidth { get; }
        public int StartHeight { get; }

        /// <summary>Tiene una mochila comprada (más grande que la de arranque).</summary>
        public bool Upgraded => Grid.Width != StartWidth || Grid.Height != StartHeight;

        public GridInventory Grid { get; private set; }

        /// <summary>El efectivo encima: la suma de las pilas de plata de la grilla.</summary>
        public int Cash => Grid.CountOf(LootItem.CashName);

        /// <summary>Cuánta plata entra todavía (lo que falta en las pilas más las casillas libres).</summary>
        public int CashRoom => Grid.RoomFor(LootItem.Money);

        public int TotalValue => Grid.TotalValue;
        public bool IsEmpty => Grid.IsEmpty;

        /// <summary>Suma efectivo a la grilla: primero a las pilas que tienen lugar, después en casillas libres. Devuelve cuánto entró.</summary>
        public int AddCash(int amount) => amount > 0 ? Grid.Add(LootItem.Money, amount) : 0;

        /// <summary>Saca efectivo si alcanza (todo o nada), de las pilas más chicas primero. Devuelve si lo sacó.</summary>
        public bool TakeCash(int amount)
        {
            if (amount <= 0 || amount > Cash) return false;
            Grid.TakeAmount(LootItem.CashName, amount);
            return true;
        }

        /// <summary>
        /// Cambia la mochila por una más grande (mercado negro del Parador): lo que llevaba pasa a la nueva en el mismo lugar.
        /// Solo si es al menos igual de ancha y de alta, y más grande en algo. Devuelve si la cambió.
        /// </summary>
        public bool Upgrade(int width, int height)
        {
            if (width < Grid.Width || height < Grid.Height || (width == Grid.Width && height == Grid.Height)) return false;
            var bigger = new GridInventory(width, height);
            foreach (GridItem item in Grid.Items) bigger.TryPlace(item.Item, item.X, item.Y, item.Rotated, item.Count);
            Grid = bigger;
            return true;
        }

        /// <summary>
        /// Pierde la mochila comprada (caer preso sin rendirse): vuelve a la de arranque con lo que entre de lo que llevaba
        /// (al caer preso ya está vacía). Devuelve si tenía una comprada.
        /// </summary>
        public bool LoseEquipment()
        {
            if (!Upgraded) return false;
            var start = new GridInventory(StartWidth, StartHeight);
            foreach (GridItem item in Grid.Items) start.TryPlace(item.Item, item.X, item.Y, item.Rotated, item.Count);
            Grid = start;
            return true;
        }

        /// <summary>Se pierde lo que lleva (arresto): la plata y lo de la mochila. Devuelve cuánto valía.</summary>
        public int Clear() => Grid.Clear();

        /// <summary>Copia del servidor (F2): la mochila pasa a ser exactamente esta grilla.</summary>
        public void Restore(GridInventory grid)
        {
            if (grid != null) Grid = grid;
        }
    }
}
