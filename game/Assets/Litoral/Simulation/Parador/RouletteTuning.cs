using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Números de la ruleta del Parador (un solo cero). Los pagos incluyen lo apostado (×36 devuelve 36 veces). Se juega
    /// solo con fichas (sesión 19, como en el género): objetos de la mochila que se cambian 1 a 1 por efectivo en la mesa.
    /// </summary>
    public sealed class RouletteTuning
    {
        public int StraightPayout;
        public int DozenPayout;
        /// <summary>Color, par/impar y mitad.</summary>
        public int EvenMoneyPayout;
        /// <summary>s con las apuestas abiertas en cada tirada (con cuenta regresiva).</summary>
        public float BettingSeconds;
        /// <summary>s que gira la rueda.</summary>
        public float SpinSeconds;
        /// <summary>s que se ve el resultado (se marca y se paga) antes de limpiar el tablero.</summary>
        public float ResultSeconds;
        /// <summary>$ ganados a partir de los cuales sale el cartel grande.</summary>
        public int BigWin;
        /// <summary>$ de cada ficha, de la más chica a la más grande.</summary>
        public int[] ChipValues = { 1000 };
        /// <summary>Rareza (color) de cada ficha, en el mismo orden.</summary>
        public ItemRarity[] ChipRarities = { ItemRarity.Common };
        /// <summary>Fichas que entran en una casilla de la mochila.</summary>
        public int ChipStack = 100;
        /// <summary>$ máximos en un mismo lugar del tablero.</summary>
        public int MaxBet;

        public int ChipCount => ChipValues.Length;

        /// <summary>La ficha como objeto de la mochila ("Ficha de $ 1.000").</summary>
        public LootItem Chip(int index)
        {
            int value = ChipValues[index];
            ItemRarity rarity = index < ChipRarities.Length ? ChipRarities[index] : ItemRarity.Common;
            return new LootItem(LootItem.ChipPrefix + Money(value), value, 1, 1, rarity, ChipStack);
        }

        /// <summary>"$ 25.000" (con punto de miles, como el resto del juego).</summary>
        public static string Money(int amount)
        {
            string digits = (amount < 0 ? -amount : amount).ToString();
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) text.Append('.');
                text.Append(digits[i]);
            }
            return (amount < 0 ? "-$ " : "$ ") + text;
        }
    }
}
