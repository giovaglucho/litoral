using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    public sealed class FixtureRuntime
    {
        public bool Opened;
        /// <summary>Vitrina con el vidrio roto.</summary>
        public bool Smashed;
        /// <summary>Lo que quedó adentro del mueble abierto (la plata va directo al bolsillo).</summary>
        public GridInventory Contents;
    }
}
