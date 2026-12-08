using System;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Resuelve lo que sale de un mueble al abrirlo: la plata entre su mínimo y su máximo, los objetos fijos y
    /// los sorteos de su tabla (como en el género, la caja fuerte casi siempre da poco y a veces algo raro).
    /// </summary>
    public static class LootRoller
    {
        public static LootContents Roll(LootContents spec, Random random)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var result = new LootContents { Cash = Between(spec.Cash, spec.CashMax, random) };
            result.Items.AddRange(spec.Items);
            float total = 0f;
            foreach (LootDraw draw in spec.Table) total += Math.Max(0f, draw.Weight);
            if (total <= 0f) return result;
            for (int i = 0; i < spec.Draws; i++)
            {
                LootDraw draw = Pick(spec, total, random);
                if (draw == null) continue;
                if (draw.Item.HasValue) result.Items.Add(draw.Item.Value);
                else result.Cash += Between(draw.CashMin, draw.CashMax, random);
            }
            return result;
        }

        /// <summary>Plata entre min y max (incluidos); si max no supera a min, siempre min.</summary>
        private static int Between(int min, int max, Random random) => max > min ? random.Next(min, max + 1) : min;

        private static LootDraw Pick(LootContents spec, float total, Random random)
        {
            double roll = random.NextDouble() * total;
            foreach (LootDraw draw in spec.Table)
            {
                float weight = Math.Max(0f, draw.Weight);
                if (roll < weight) return draw;
                roll -= weight;
            }
            return spec.Table.Count > 0 ? spec.Table[spec.Table.Count - 1] : null;
        }
    }
}
