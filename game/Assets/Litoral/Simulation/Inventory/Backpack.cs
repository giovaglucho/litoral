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
        public GridInventory Grid { get; }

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
