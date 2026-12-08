using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Trash
{
    /// <summary>Una fila de la tabla de lo que puede salir de un contenedor (o de un paquete).</summary>
    public sealed class TrashLoot
    {
        public string Name;
        public TrashLootKind Kind;
        /// <summary>Peso para sortear (más alto, más común).</summary>
        public float Weight = 1f;
        /// <summary>$ de cada uno (en efectivo: de MinValue a MaxValue, redondeado a $ 100).</summary>
        public int MinValue;
        public int MaxValue;
        public int Width = 1;
        public int Height = 1;
        public ItemRarity Rarity;
        /// <summary>Cuántos entran en una pila (1 = no se apila).</summary>
        public int StackLimit = 1;
        /// <summary>Cuántos salen juntos (una pila de MinCount a MaxCount).</summary>
        public int MinCount = 1;
        public int MaxCount = 1;
    }
}
