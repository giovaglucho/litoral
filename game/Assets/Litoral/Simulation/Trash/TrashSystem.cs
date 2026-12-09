using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Trash
{
    /// <summary>
    /// Contenedores de basura (GDD 3.0): cualquiera los revisa (vecino o ladrón), sin alarma ni denuncia.
    /// E abre la grilla tapada; cada cosa se revela una tras otra (1,1 s). El efectivo pasa directo a la plata encima;
    /// lo demás se pasa a la mochila. Al alejarse se cierra (lo revelado queda revelado). Se vuelve a llenar a los
    /// 10 minutos de haberlo abierto.
    /// </summary>
    public static class TrashSystem
    {
        public static TrashBin AddBin(TrashState state, string id, Vec3 position, TrashTuning tuning)
        {
            var bin = new TrashBin(id, position, tuning.GridWidth, tuning.GridHeight);
            state.Bins.Add(bin);
            Fill(state, bin, tuning);
            return bin;
        }

        /// <summary>Lo vacía y lo vuelve a llenar con 1 a 3 cosas sorteadas, todo tapado.</summary>
        public static void Fill(TrashState state, TrashBin bin, TrashTuning tuning)
        {
            bin.Grid.Clear();
            bin.Hidden.Clear();
            bin.Touched = false;
            int count = state.Random.Next(tuning.MinItems, tuning.MaxItems + 1);
            for (int i = 0; i < count; i++)
            {
                TrashLoot pick = Pick(state.Random, tuning.Loot);
                if (pick == null) break;
                LootItem item = ToItem(state.Random, pick, out int cash);
                GridItem placed = PlaceRandom(state.Random, bin.Grid, item, cash > 0 ? cash : Amount(state.Random, pick));
                if (placed != null) bin.Hidden.Add(placed);
            }
            // Se revela de arriba abajo y de izquierda a derecha, como se revisa una grilla.
            bin.Hidden.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        }

        public static void Tick(TrashState state, CharacterState player, TrashInput input, Backpack bag,
            TrashTuning tuning, float deltaTime)
        {
            state.Events.Clear();
            state.Time += deltaTime;

            foreach (TrashBin bin in state.Bins)
            {
                if (bin.Touched && state.Time >= bin.RefillAt && state.OpenBin != bin)
                {
                    Fill(state, bin, tuning);
                    state.Events.Add(TrashEvent.Refilled);
                }
            }

            state.Near = Nearest(state, player.Position, tuning.InteractDistance);

            TrashBin open = state.OpenBin;
            if (open != null)
            {
                if ((open.Position - player.Position).HorizontalLength > tuning.CloseDistance)
                {
                    Close(state);
                    return;
                }
                Reveal(state, open, bag, tuning, deltaTime);
                return;
            }

            if (input.PressUse && state.Near >= 0) OpenBin(state, state.Near, tuning);
        }

        public static void OpenBin(TrashState state, int index, TrashTuning tuning)
        {
            TrashBin bin = state.Bins[index];
            state.Open = index;
            state.RevealTimer = 0f;
            if (!bin.Touched)
            {
                bin.Touched = true;
                bin.RefillAt = state.Time + tuning.RefillSeconds;
            }
            state.Events.Add(TrashEvent.Opened);
        }

        public static void Close(TrashState state)
        {
            if (state.Open < 0) return;
            state.Open = -1;
            state.RevealTimer = 0f;
            state.Events.Add(TrashEvent.Closed);
        }

        private static void Reveal(TrashState state, TrashBin bin, Backpack bag, TrashTuning tuning, float deltaTime)
        {
            if (bin.Hidden.Count == 0) return;
            state.RevealTimer += deltaTime;
            if (state.RevealTimer < tuning.RevealSeconds) return;
            state.RevealTimer = 0f;
            GridItem item = bin.Hidden[0];
            bin.Hidden.RemoveAt(0);
            if (item.Item.IsCash)
            {
                // La plata queda en el contenedor como cualquier objeto (sesión 19): se pasa a la mochila si hay lugar.
                state.LastCash = item.Value;
                state.Events.Add(TrashEvent.CashFound);
            }
            else
            {
                state.Events.Add(TrashEvent.Revealed);
            }
            if (bin.Hidden.Count == 0) state.Events.Add(TrashEvent.Searched);
        }

        /// <summary>Lo que falta para revelar la próxima cosa (0 a 1), o -1 si no queda nada tapado.</summary>
        public static float RevealProgress(TrashState state, TrashTuning tuning)
        {
            TrashBin bin = state.OpenBin;
            if (bin == null || bin.Hidden.Count == 0) return -1f;
            return Math.Clamp(state.RevealTimer / Math.Max(tuning.RevealSeconds, 0.01f), 0f, 1f);
        }

        /// <summary>Mover entre el contenedor abierto y la mochila: solo lo ya revelado.</summary>
        public static bool CanTake(TrashState state, GridItem item)
        {
            TrashBin bin = state.OpenBin;
            return bin != null && !bin.IsHidden(item);
        }

        /// <summary>
        /// Abre un paquete que está en esa grilla: se convierte en uno de los objetos posibles (sorteado),
        /// en el mismo lugar si entra. Devuelve el objeto nuevo, o null si no era un paquete o no hay lugar.
        /// </summary>
        public static GridItem OpenPackage(TrashState state, GridInventory grid, GridItem package, TrashTuning tuning)
        {
            if (package == null || !package.Item.Opens || !grid.Contains(package)) return null;
            TrashLoot pick = Pick(state.Random, tuning.PackageContents);
            if (pick == null) return null;
            if (package.Count > 1)
            {
                // De una pila de paquetes se abre uno solo.
                LootItem one = ToItem(state.Random, pick, out int cashOne);
                GridItem single = cashOne > 0 ? AddAndFind(grid, one, cashOne) : grid.TryAutoPlace(one);
                if (single == null) return null;
                grid.Take(package, 1);
                Opened(state, single);
                return single;
            }
            LootItem inside = ToItem(state.Random, pick, out int cash);
            GridItem result = grid.Replace(package, inside, cash > 0 ? cash : 1);
            if (result != null) Opened(state, result);
            return result;
        }

        private static void Opened(TrashState state, GridItem result)
        {
            state.LastPackage = result.Item.Name;
            state.Events.Add(TrashEvent.PackageOpened);
        }

        /// <summary>Nombre del efectivo en la grilla (pasa directo a la plata encima al revelarse).</summary>
        public const string CashName = LootItem.CashName;

        private static int Nearest(TrashState state, Vec3 position, float radius)
        {
            int best = -1;
            float bestDistance = radius;
            for (int i = 0; i < state.Bins.Count; i++)
            {
                float d = (state.Bins[i].Position - position).HorizontalLength;
                if (d <= bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        private static TrashLoot Pick(Random random, System.Collections.Generic.List<TrashLoot> table)
        {
            float total = 0f;
            foreach (TrashLoot loot in table) total += Math.Max(0f, loot.Weight);
            if (total <= 0f) return null;
            double roll = random.NextDouble() * total;
            foreach (TrashLoot loot in table)
            {
                roll -= Math.Max(0f, loot.Weight);
                if (roll < 0) return loot;
            }
            return table[table.Count - 1];
        }

        /// <summary>El objeto de esa entrada. Si es plata, <paramref name="cash"/> es el monto (la cantidad de la pila); si no, 0.</summary>
        private static LootItem ToItem(Random random, TrashLoot loot, out int cash)
        {
            cash = 0;
            if (loot.Kind == TrashLootKind.Cash)
            {
                // Redondeado a $ 10 (los billetes sueltos de un contenedor).
                int amount = random.Next(loot.MinValue / 10, loot.MaxValue / 10 + 1) * 10;
                cash = Math.Max(10, amount);
                return LootItem.Money;
            }
            int value = loot.MaxValue > loot.MinValue ? random.Next(loot.MinValue, loot.MaxValue + 1) : loot.MinValue;
            return new LootItem(loot.Name, value, loot.Width, loot.Height, loot.Rarity, loot.StackLimit,
                loot.Kind == TrashLootKind.Package);
        }

        private static int Amount(Random random, TrashLoot loot) =>
            loot.Kind == TrashLootKind.Cash ? 1 : random.Next(Math.Max(1, loot.MinCount), Math.Max(1, loot.MaxCount) + 1);

        private static GridItem AddAndFind(GridInventory grid, LootItem item, int count)
        {
            if (grid.Add(item, count) == 0) return null;
            GridItem found = null;
            foreach (GridItem existing in grid.Items)
            {
                if (existing.Item.Name == item.Name) found = existing;
            }
            return found;
        }

        /// <summary>En un lugar al azar de la grilla (como cae en un contenedor); si no, en el primero libre.</summary>
        private static GridItem PlaceRandom(Random random, GridInventory grid, LootItem item, int count)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                bool rotated = item.Width != item.Height && random.Next(3) == 0;
                int w = rotated ? item.Height : item.Width;
                int h = rotated ? item.Width : item.Height;
                if (w > grid.Width || h > grid.Height) continue;
                int x = random.Next(grid.Width - w + 1);
                int y = random.Next(grid.Height - h + 1);
                GridItem placed = grid.TryPlace(item, x, y, rotated, count);
                if (placed != null) return placed;
            }
            int added = grid.Add(item, count);
            if (added == 0) return null;
            foreach (GridItem existing in grid.Items)
            {
                if (existing.Item.Name == item.Name) return existing;
            }
            return null;
        }
    }
}
