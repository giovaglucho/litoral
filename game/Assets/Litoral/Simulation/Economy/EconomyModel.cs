using System;
using System.Collections.Generic;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Trash;

namespace Litoral.Simulation.Economy
{
    /// <summary>
    /// Cuánta plata deja cada fuente, con las mismas reglas del juego (sorteo de los muebles, objeto extra por la
    /// fama, precio del reducidor y llenado de los contenedores). Lo usa la planilla de economía para jugar miles
    /// de golpes en un segundo y comparar antes y después de tocar los números.
    /// </summary>
    public static class EconomyModel
    {
        /// <summary>
        /// Un golpe completo: abre todos los muebles, se lleva todo (si entra) y vende los objetos al reducidor.
        /// Devuelve la plata final (efectivo más lo que paga el reducidor con esa fama).
        /// </summary>
        public static int HeistValue(IReadOnlyList<LootContents> fixtures, IReadOnlyList<LootItem> bonusItems,
            float extraLootChance, FenceTuning fence, float fameFactor, Random random)
        {
            if (fixtures == null) throw new ArgumentNullException(nameof(fixtures));
            int total = 0;
            foreach (LootContents spec in fixtures)
            {
                // Mismo orden que HeistSystem.TakeLoot: primero el sorteo del mueble, después el objeto extra.
                LootContents loot = LootRoller.Roll(spec, random);
                total += loot.Cash;
                foreach (LootItem item in loot.Items) total += FenceSystem.PriceOf(item, fence, fameFactor);
                if (bonusItems != null && bonusItems.Count > 0 && extraLootChance > 0f && random.NextDouble() < extraLootChance)
                {
                    total += FenceSystem.PriceOf(bonusItems[random.Next(bonusItems.Count)], fence, fameFactor);
                }
            }
            return total;
        }

        /// <summary>
        /// Un contenedor de basura recién lleno: el efectivo directo y lo demás vendido (los paquetes, abiertos).
        /// </summary>
        public static int BinValue(TrashTuning trash, FenceTuning fence, float fameFactor, int seed)
        {
            var state = new TrashState(seed);
            TrashBin bin = TrashSystem.AddBin(state, "planilla", Vec3.Zero, trash);
            int total = 0;
            var items = new List<GridItem>(bin.Grid.Items);
            foreach (GridItem placed in items)
            {
                GridItem item = placed;
                if (item.Item.Opens)
                {
                    for (int i = item.Count; i > 0 && item != null && item.Item.Opens; i--)
                    {
                        GridItem opened = TrashSystem.OpenPackage(state, bin.Grid, item, trash);
                        if (opened == null) break;
                        total += FenceSystem.PriceOf(opened.Item, fence, fameFactor);
                        if (!bin.Grid.Contains(item)) break;
                    }
                    continue;
                }
                if (item.Item.Name == TrashSystem.CashName) total += item.Value;
                else total += FenceSystem.PriceOf(item.Item, fence, fameFactor) * item.Count;
            }
            return total;
        }

        /// <summary>Promedio, mediana y percentiles de una lista de resultados.</summary>
        public static EconomySummary Summarize(IList<int> samples)
        {
            if (samples == null || samples.Count == 0) return new EconomySummary();
            var sorted = new List<int>(samples);
            sorted.Sort();
            long sum = 0;
            foreach (int value in sorted) sum += value;
            return new EconomySummary
            {
                Mean = (float)sum / sorted.Count,
                P10 = Percentile(sorted, 0.10f),
                Median = Percentile(sorted, 0.50f),
                P90 = Percentile(sorted, 0.90f),
                Max = sorted[sorted.Count - 1],
            };
        }

        private static int Percentile(List<int> sorted, float p)
        {
            int index = (int)Math.Round(p * (sorted.Count - 1));
            return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
        }
    }
}
