using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>Precios y medidas del mercado negro del Parador (vienen de los datos de diseño).</summary>
    public sealed class MarketTuning
    {
        public int MediumBagWidth;
        public int MediumBagHeight;
        public int MediumBagPrice;
        public int BigBagWidth;
        public int BigBagHeight;
        public int BigBagPrice;
        /// <summary>$ cada ganzúa.</summary>
        public int LockpickPrice;
        /// <summary>$ que paga el reducidor por cada una.</summary>
        public int LockpickValue;
        /// <summary>Ganzúas por casilla de la mochila.</summary>
        public int LockpickStack;
        /// <summary>Ganzúas que se compran de una vez con Ctrl.</summary>
        public int LockpickBulk;

        /// <summary>La ganzúa como objeto de la mochila (una casilla, se apila).</summary>
        public LootItem Lockpick => new LootItem(LootItem.LockpickName, LockpickValue, 1, 1, ItemRarity.Common, LockpickStack);

        /// <summary>Precio de uno.</summary>
        public int Price(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return MediumBagPrice;
                case MarketItem.BigBag: return BigBagPrice;
                case MarketItem.Lockpick: return LockpickPrice;
                default: return 0;
            }
        }
    }
}
