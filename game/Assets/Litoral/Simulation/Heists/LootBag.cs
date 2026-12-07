using System.Collections.Generic;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Lo que lleva encima el ladrón: plata sucia y objetos. Por ahora es una lista simple;
    /// la mochila en grilla llega en H2.4.
    /// </summary>
    public sealed class LootBag
    {
        public int Cash { get; private set; }
        public List<LootItem> Items { get; } = new List<LootItem>();

        public int TotalValue
        {
            get
            {
                int total = Cash;
                foreach (LootItem item in Items) total += item.Value;
                return total;
            }
        }

        public bool IsEmpty => Cash == 0 && Items.Count == 0;

        public void Add(LootContents contents)
        {
            Cash += contents.Cash;
            Items.AddRange(contents.Items);
        }

        /// <summary>Se pierde todo (arresto): devuelve cuánto valía.</summary>
        public int Clear()
        {
            int lost = TotalValue;
            Cash = 0;
            Items.Clear();
            return lost;
        }
    }
}
