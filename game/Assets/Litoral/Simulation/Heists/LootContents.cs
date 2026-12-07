using System.Collections.Generic;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    /// <summary>Lo que hay adentro de un mueble: plata y objetos (vienen de los datos).</summary>
    public sealed class LootContents
    {
        public int Cash;
        public readonly List<LootItem> Items = new List<LootItem>();

        public int TotalValue
        {
            get
            {
                int total = Cash;
                foreach (LootItem item in Items) total += item.Value;
                return total;
            }
        }
    }
}
