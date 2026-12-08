using System.Collections.Generic;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    public sealed class FixtureRuntime
    {
        public bool Opened;
        /// <summary>Vitrina con el vidrio roto.</summary>
        public bool Smashed;
        /// <summary>Lo que quedó adentro del mueble abierto (la plata, como "Efectivo").</summary>
        public GridInventory Contents;
        /// <summary>Lo que todavía no se reveló, en el orden en que se va a revelar (como la basura).</summary>
        public readonly List<GridItem> Hidden = new List<GridItem>();

        public bool IsHidden(GridItem item) => Hidden.Contains(item);
    }
}
