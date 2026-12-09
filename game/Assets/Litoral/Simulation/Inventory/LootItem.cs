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

        /// <summary>Nombre de la plata: un objeto de la grilla (sesión 19, como en el género), $ 1 por unidad de la pila.</summary>
        public const string CashName = "Efectivo";

        /// <summary>Cuánta plata junta una pila de una casilla (GDD §6: hasta $ 25.000; pasado eso, otra casilla).</summary>
        public const int CashStack = 25000;

        /// <summary>La plata como objeto: cada unidad vale $ 1 y la cantidad de la pila es el monto.</summary>
        public static LootItem Money => new LootItem(CashName, 1, 1, 1, ItemRarity.Common, CashStack);

        public bool IsCash => Name == CashName;

        /// <summary>Comienzo del nombre de las fichas de la ruleta ("Ficha de $ 1.000"): se apilan y se cambian en la timba.</summary>
        public const string ChipPrefix = "Ficha de ";

        public bool IsChip => Name != null && Name.StartsWith(ChipPrefix, System.StringComparison.Ordinal);

        /// <summary>Nombre de la ganzúa: objeto de la mochila, de un solo uso (se gasta una por puerta o caja abierta sin romper).</summary>
        public const string LockpickName = "Ganzúa";

        /// <summary>Herramienta (la ganzúa): va en la mochila pero no es botín para vender.</summary>
        public bool IsTool => Name == LockpickName;
    }
}
