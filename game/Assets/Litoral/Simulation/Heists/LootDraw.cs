using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Una fila de la tabla de sorteo de un mueble (la caja fuerte): con su peso, da un objeto, plata entre un
    /// mínimo y un máximo, o nada (sin objeto y sin plata).
    /// </summary>
    public sealed class LootDraw
    {
        public float Weight;
        /// <summary>El objeto que sale, o null si la fila es plata o nada.</summary>
        public LootItem? Item;
        public int CashMin;
        public int CashMax;
    }
}
