namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Un objeto: nombre para mostrar, lo que vale (cada uno), cuántas celdas ocupa en la grilla, su rareza,
    /// cuántos se apilan en una celda (la basura, de a 50) y si se abre (los paquetes).
    /// </summary>
    public readonly struct LootItem
    {
        public LootItem(string name, int value, int width = 1, int height = 1,
            ItemRarity rarity = ItemRarity.Common, int stackLimit = 1, bool opens = false)
        {
            Name = name;
            Value = value;
            Width = width < 1 ? 1 : width;
            Height = height < 1 ? 1 : height;
            Rarity = rarity;
            StackLimit = stackLimit < 1 ? 1 : stackLimit;
            Opens = opens;
        }

        public string Name { get; }
        /// <summary>Lo que vale uno.</summary>
        public int Value { get; }
        public int Width { get; }
        public int Height { get; }
        public ItemRarity Rarity { get; }
        /// <summary>Cuántos entran en la misma pila (1 = no se apila).</summary>
        public int StackLimit { get; }
        /// <summary>Se abre con clic derecho → Abrir (un paquete) y se convierte en otro objeto.</summary>
        public bool Opens { get; }

        public bool Stacks => StackLimit > 1;

        /// <summary>Nombre de la plata en una grilla (al llegar a la mochila pasa a la plata encima).</summary>
        public const string CashName = "Efectivo";

        public bool IsCash => Name == CashName;

        /// <summary>Nombre de la ganzúa: objeto de la mochila, de un solo uso (se gasta una por puerta o caja abierta sin romper).</summary>
        public const string LockpickName = "Ganzúa";

        /// <summary>Herramienta (la ganzúa): va en la mochila pero no es botín para vender.</summary>
        public bool IsTool => Name == LockpickName;
    }
}
