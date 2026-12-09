using Litoral.Simulation.Inventory;
using UnityEngine;

namespace Litoral.Client.Inventory
{
    /// <summary>
    /// Color de cada objeto según su rareza (en la grilla, en el mapa y en el códex):
    /// común gris, poco común verde, raro violeta, legendario amarillo, épico rosa y exótico rojo.
    /// </summary>
    public static class ItemColors
    {
        /// <summary>Fondo del objeto en la grilla.</summary>
        public static Color For(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Uncommon: return new Color(0.2f, 0.46f, 0.27f);
                case ItemRarity.Rare: return new Color(0.42f, 0.29f, 0.62f);
                case ItemRarity.Legendary: return new Color(0.7f, 0.53f, 0.1f);
                case ItemRarity.Epic: return new Color(0.66f, 0.22f, 0.5f);
                case ItemRarity.Exotic: return new Color(0.66f, 0.14f, 0.12f);
                default: return new Color(0.36f, 0.37f, 0.4f);
            }
        }

        /// <summary>El mismo color, más vivo (bordes, texto en el mapa).</summary>
        public static Color Edge(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Uncommon: return new Color(0.42f, 0.86f, 0.52f);
                case ItemRarity.Rare: return new Color(0.72f, 0.55f, 1f);
                case ItemRarity.Legendary: return new Color(1f, 0.82f, 0.25f);
                case ItemRarity.Epic: return new Color(1f, 0.5f, 0.82f);
                case ItemRarity.Exotic: return new Color(1f, 0.4f, 0.34f);
                default: return new Color(0.72f, 0.73f, 0.76f);
            }
        }

        public static string RarityName(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Uncommon: return "poco común";
                case ItemRarity.Rare: return "raro";
                case ItemRarity.Legendary: return "legendario";
                case ItemRarity.Epic: return "épico";
                case ItemRarity.Exotic: return "exótico";
                default: return "común";
            }
        }
    }
}
