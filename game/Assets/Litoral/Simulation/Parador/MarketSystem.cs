using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Reglas del mercado negro del Parador (H3.2): se paga con el efectivo encima; las mochilas reemplazan a la actual
    /// (lo que llevaba pasa a la nueva) y el juego de ganzúas acorta las ganzúas en los golpes.
    /// </summary>
    public static class MarketSystem
    {
        public static MarketRefusal CanBuy(MarketItem item, Backpack bag, Loadout loadout, MarketTuning tuning)
        {
            if (Owns(item, bag, loadout, tuning)) return MarketRefusal.Owned;
            if (item != MarketItem.Lockpicks)
            {
                Size(item, tuning, out int width, out int height);
                if (width <= bag.Grid.Width && height <= bag.Grid.Height) return MarketRefusal.Smaller;
            }
            if (bag.Cash < tuning.Price(item)) return MarketRefusal.NoCash;
            return MarketRefusal.None;
        }

        /// <summary>Lo compra si se puede: cobra el efectivo y lo aplica.</summary>
        public static MarketRefusal Buy(MarketItem item, Backpack bag, Loadout loadout, MarketTuning tuning)
        {
            MarketRefusal refusal = CanBuy(item, bag, loadout, tuning);
            if (refusal != MarketRefusal.None) return refusal;
            bag.TakeCash(tuning.Price(item));
            if (item == MarketItem.Lockpicks)
            {
                loadout.Lockpicks = true;
            }
            else
            {
                Size(item, tuning, out int width, out int height);
                bag.Upgrade(width, height);
            }
            return MarketRefusal.None;
        }

        /// <summary>Ya lo tiene (la mochila exacta, o el juego de ganzúas).</summary>
        public static bool Owns(MarketItem item, Backpack bag, Loadout loadout, MarketTuning tuning)
        {
            if (item == MarketItem.Lockpicks) return loadout.Lockpicks;
            Size(item, tuning, out int width, out int height);
            return bag.Grid.Width == width && bag.Grid.Height == height;
        }

        public static void Size(MarketItem item, MarketTuning tuning, out int width, out int height)
        {
            bool big = item == MarketItem.BigBag;
            width = big ? tuning.BigBagWidth : tuning.MediumBagWidth;
            height = big ? tuning.BigBagHeight : tuning.MediumBagHeight;
        }
    }
}
