using UnityEngine;

namespace Litoral.Client.Inventory
{
    /// <summary>Color de cada objeto en la grilla (sale del nombre: el mismo objeto, siempre del mismo color).</summary>
    public static class ItemColors
    {
        public static Color For(string name)
        {
            unchecked
            {
                int hash = 17;
                foreach (char c in name) hash = hash * 31 + c;
                float hue = (hash & 0xFFFF) / 65535f;
                return Color.HSVToRGB(hue, 0.42f, 0.5f);
            }
        }
    }
}
