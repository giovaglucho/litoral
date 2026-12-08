using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    /// <summary>Un objeto en la fila para pasar del mueble a la mochila: a una celda dada o al primer lugar libre.</summary>
    public sealed class PendingTake
    {
        public GridItem Item;
        public GridInventory To;
        public int X, Y;
        public bool Rotated;
        public bool Quick;
    }
}
