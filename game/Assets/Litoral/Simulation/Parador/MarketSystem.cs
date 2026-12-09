using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Reglas del mercado negro del Parador (H3.2): se paga con el efectivo encima. Las mochilas son equipo y reemplazan a la
    /// actual (lo que llevaba pasa a la nueva); la ganzúa es un objeto que va a la mochila, de a una o de a varias.
    /// </summary>
    public static class MarketSystem
    {
        /// <summary>Si se pueden comprar <paramref name="count"/> (solo la ganzúa se compra de a varias).</summary>
        public static MarketRefusal CanBuy(MarketItem item, Backpack bag, MarketTuning tuning, int count = 1)
        {
            if (count < 1) count = 1;
            if (item == MarketItem.Lockpick)
            {
                if (bag.Cash < tuning.LockpickPrice * count) return MarketRefusal.NoCash;
                if (bag.Grid.RoomFor(tuning.Lockpick) < count) return MarketRefusal.NoRoom;
                return MarketRefusal.None;
            }
            if (Owns(item, bag, tuning)) return MarketRefusal.Owned;
            Size(item, tuning, out int width, out int height);
            if (width <= bag.Grid.Width && height <= bag.Grid.Height) return MarketRefusal.Smaller;
            if (bag.Cash < tuning.Price(item)) return MarketRefusal.NoCash;
            return MarketRefusal.None;
        }

        /// <summary>
        /// Cuántas ganzúas se pueden comprar de una vez, hasta <paramref name="wanted"/>: las que alcanzan con el efectivo y
        /// entran en la mochila.
        /// </summary>
        public static int Affordable(Backpack bag, MarketTuning tuning, int wanted)
        {
            int byCash = tuning.LockpickPrice > 0 ? bag.Cash / tuning.LockpickPrice : wanted;
            int byRoom = bag.Grid.RoomFor(tuning.Lockpick);
            int n = wanted;
            if (byCash < n) n = byCash;
            if (byRoom < n) n = byRoom;
            return n < 0 ? 0 : n;
        }

        /// <summary>Lo compra si se puede: cobra el efectivo y lo aplica (la mochila nueva, o las ganzúas a la mochila).</summary>
        public static MarketRefusal Buy(MarketItem item, Backpack bag, MarketTuning tuning, int count = 1)
        {
            if (count < 1) count = 1;
            MarketRefusal refusal = CanBuy(item, bag, tuning, count);
            if (refusal != MarketRefusal.None) return refusal;
            if (item == MarketItem.Lockpick)
            {
                bag.TakeCash(tuning.LockpickPrice * count);
                bag.Grid.Add(tuning.Lockpick, count);
                return MarketRefusal.None;
            }
            bag.TakeCash(tuning.Price(item));
            Size(item, tuning, out int width, out int height);
            bag.Upgrade(width, height);
            return MarketRefusal.None;
        }

        /// <summary>Ya tiene esa mochila exacta (las ganzúas no se "tienen": se compran las que se quiera).</summary>
        public static bool Owns(MarketItem item, Backpack bag, MarketTuning tuning)
        {
            if (item == MarketItem.Lockpick) return false;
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
