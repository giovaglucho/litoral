namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Lo que lleva encima el ladrón: plata sucia en efectivo (no ocupa lugar) y una mochila en grilla.
    /// Se pierde entera si lo arrestan (GDD §6).
    /// </summary>
    public sealed class Backpack
    {
        public Backpack(int width, int height)
        {
            Grid = new GridInventory(width, height);
        }

        public int Cash { get; private set; }
        public GridInventory Grid { get; private set; }

        public int TotalValue => Cash + Grid.TotalValue;
        public bool IsEmpty => Cash == 0 && Grid.IsEmpty;

        public void AddCash(int amount)
        {
            if (amount > 0) Cash += amount;
        }

        /// <summary>Saca efectivo si alcanza (todo o nada). Devuelve si lo sacó.</summary>
        public bool TakeCash(int amount)
        {
            if (amount <= 0 || amount > Cash) return false;
            Cash -= amount;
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

        /// <summary>Se pierde todo (arresto): devuelve cuánto valía.</summary>
        public int Clear()
        {
            int lost = TotalValue;
            Cash = 0;
            Grid.Clear();
            return lost;
        }
    }
}
