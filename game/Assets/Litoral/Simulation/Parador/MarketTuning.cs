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
        public int LockpicksPrice;
        /// <summary>Cuánto tardan las ganzúas con el juego comprado (0,7 = 30 % más rápido).</summary>
        public float LockpicksTimeFactor;

        public int Price(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return MediumBagPrice;
                case MarketItem.BigBag: return BigBagPrice;
                case MarketItem.Lockpicks: return LockpicksPrice;
                default: return 0;
            }
        }
    }
}
