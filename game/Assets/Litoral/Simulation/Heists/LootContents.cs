using System.Collections.Generic;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Lo que hay adentro de un mueble (vienen de los datos): plata (fija o entre <see cref="Cash"/> y
    /// <see cref="CashMax"/>), objetos fijos y, si tiene, sorteos de una tabla. <see cref="LootRoller"/> lo resuelve.
    /// </summary>
    public sealed class LootContents
    {
        /// <summary>Plata (o la mínima, si hay <see cref="CashMax"/>).</summary>
        public int Cash;
        /// <summary>Plata máxima; si no supera a <see cref="Cash"/>, la plata es fija.</summary>
        public int CashMax;
        public readonly List<LootItem> Items = new List<LootItem>();
        /// <summary>Cuántas veces se sortea la tabla al abrir el mueble.</summary>
        public int Draws;
        public readonly List<LootDraw> Table = new List<LootDraw>();

        /// <summary>Plata más objetos fijos (lo de un mueble ya resuelto).</summary>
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
