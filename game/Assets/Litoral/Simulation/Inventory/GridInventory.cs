using System.Collections.Generic;

namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Inventario en grilla (GDD §17): la mochila, los muebles, el baúl, el escondite y los compradores usan esta
    /// misma grilla. Cada objeto ocupa un rectángulo de celdas y se puede girar.
    /// </summary>
    public sealed class GridInventory
    {
        private readonly List<GridItem> items = new List<GridItem>();

        public GridInventory(int width, int height)
        {
            Width = width < 1 ? 1 : width;
            Height = height < 1 ? 1 : height;
        }

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<GridItem> Items => items;
        public int Count => items.Count;
        public bool IsEmpty => items.Count == 0;

        /// <summary>Si lleva botín para el reducidor: algo que no sea plata, fichas ni herramientas (las ganzúas).</summary>
        public bool HasLoot
        {
            get
            {
                foreach (GridItem item in items)
                {
                    if (!item.Item.IsTool && !item.Item.IsCash && !item.Item.IsChip) return true;
                }
                return false;
            }
        }

        /// <summary>Cuántos objetos lleva sin contar las pilas de plata.</summary>
        public int CountExceptCash
        {
            get
            {
                int count = 0;
                foreach (GridItem item in items)
                {
                    if (!item.Item.IsCash) count++;
                }
                return count;
            }
        }

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (GridItem item in items) total += item.Value;
                return total;
            }
        }

        public int UsedCells
        {
            get
            {
                int cells = 0;
                foreach (GridItem item in items) cells += item.Width * item.Height;
                return cells;
            }
        }

        /// <summary>El objeto que ocupa esa celda (o null).</summary>
        public GridItem ItemAt(int x, int y)
        {
            foreach (GridItem item in items)
            {
                if (item.Covers(x, y)) return item;
            }
            return null;
        }

        /// <summary>¿Entra un rectángulo de ese tamaño con la esquina en (x, y)? <paramref name="ignore"/> no cuenta.</summary>
        public bool Fits(int width, int height, int x, int y, GridItem ignore = null)
        {
            if (x < 0 || y < 0 || x + width > Width || y + height > Height) return false;
            foreach (GridItem other in items)
            {
                if (other == ignore) continue;
                bool apart = x + width <= other.X || other.X + other.Width <= x
                    || y + height <= other.Y || other.Y + other.Height <= y;
                if (!apart) return false;
            }
            return true;
        }

        public bool CanPlace(LootItem item, int x, int y, bool rotated) =>
            Fits(rotated ? item.Height : item.Width, rotated ? item.Width : item.Height, x, y);

        /// <summary>Pone el objeto (o una pila de <paramref name="count"/>) en ese lugar; null si no entra.</summary>
        public GridItem TryPlace(LootItem item, int x, int y, bool rotated, int count = 1)
        {
            if (!CanPlace(item, x, y, rotated)) return null;
            var placed = new GridItem(item, x, y, rotated, count < 1 ? 1 : (count > item.StackLimit ? item.StackLimit : count));
            items.Add(placed);
            return placed;
        }

        /// <summary>
        /// Lo pone en el primer lugar libre (de arriba abajo, de izquierda a derecha; si no, girado).
        /// Si se apila y hay una pila igual con lugar, se suma a esa.
        /// </summary>
        public GridItem TryAutoPlace(LootItem item)
        {
            foreach (GridItem stack in items)
            {
                if (!stack.CanStack(item)) continue;
                stack.Count++;
                return stack;
            }
            return PlaceNew(item, 1);
        }

        private GridItem PlaceNew(LootItem item, int count)
        {
            if (FindSpot(item.Width, item.Height, null, out int x, out int y)) return TryPlace(item, x, y, false, count);
            if (item.Width != item.Height && FindSpot(item.Height, item.Width, null, out x, out y))
            {
                return TryPlace(item, x, y, true, count);
            }
            return null;
        }

        /// <summary>
        /// Suma <paramref name="count"/> de ese objeto: primero a las pilas que tienen lugar, después en lugares libres.
        /// Devuelve cuántos entraron.
        /// </summary>
        public int Add(LootItem item, int count)
        {
            int added = 0;
            if (item.Stacks)
            {
                foreach (GridItem stack in items)
                {
                    if (added >= count) break;
                    if (!stack.CanStack(item)) continue;
                    int n = stack.Room < count - added ? stack.Room : count - added;
                    stack.Count += n;
                    added += n;
                }
            }
            while (added < count)
            {
                int n = count - added < item.StackLimit ? count - added : item.StackLimit;
                if (PlaceNew(item, n) == null) break;
                added += n;
            }
            return added;
        }

        /// <summary>
        /// Cuántos de ese objeto entran todavía: lo que falta en sus pilas más las pilas nuevas que caben. Exacto para los
        /// objetos de una casilla (ganzúas, basura); para los más grandes cuenta un solo lugar libre.
        /// </summary>
        public int RoomFor(LootItem item)
        {
            int room = 0;
            foreach (GridItem stack in items)
            {
                if (stack.CanStack(item)) room += stack.Room;
            }
            if (item.Width == 1 && item.Height == 1) room += (Width * Height - UsedCells) * item.StackLimit;
            else if (FindSpot(item.Width, item.Height, null, out _, out _) || FindSpot(item.Height, item.Width, null, out _, out _)) room += item.StackLimit;
            return room;
        }

        /// <summary>Cuántos de ese objeto hay, sumando todas sus pilas.</summary>
        public int CountOf(string name)
        {
            int count = 0;
            foreach (GridItem item in items)
            {
                if (item.Item.Name == name) count += item.Count;
            }
            return count;
        }

        /// <summary>Gasta uno de ese objeto (de la pila más chica, para no dejar pilas sueltas). Devuelve si había.</summary>
        public bool TakeOne(string name)
        {
            GridItem smallest = null;
            foreach (GridItem item in items)
            {
                if (item.Item.Name == name && (smallest == null || item.Count < smallest.Count)) smallest = item;
            }
            if (smallest == null) return false;
            Take(smallest, 1);
            return true;
        }

        /// <summary>
        /// Saca <paramref name="amount"/> de ese objeto sumando sus pilas, empezando por la más chica (así se liberan casillas).
        /// Devuelve cuánto sacó (menos si no había tanto).
        /// </summary>
        public int TakeAmount(string name, int amount)
        {
            int taken = 0;
            while (taken < amount)
            {
                GridItem smallest = null;
                foreach (GridItem item in items)
                {
                    if (item.Item.Name == name && (smallest == null || item.Count < smallest.Count)) smallest = item;
                }
                if (smallest == null) break;
                int n = smallest.Count < amount - taken ? smallest.Count : amount - taken;
                Take(smallest, n);
                taken += n;
            }
            return taken;
        }

        /// <summary>Una copia (para probar un cambio antes de hacerlo: si entra lo que se compra o se vende).</summary>
        public GridInventory Clone()
        {
            var copy = new GridInventory(Width, Height);
            foreach (GridItem item in items) copy.items.Add(new GridItem(item.Item, item.X, item.Y, item.Rotated, item.Count));
            return copy;
        }

        /// <summary>Saca <paramref name="count"/> de la pila (si quedan 0, el objeto se va de la grilla).</summary>
        public void Take(GridItem item, int count)
        {
            if (!items.Contains(item) || count <= 0) return;
            item.Count -= count;
            if (item.Count <= 0) items.Remove(item);
        }

        /// <summary>
        /// Cambia un objeto por otro en el mismo lugar (abrir un paquete). Si el nuevo no entra ahí, va al primer
        /// lugar libre; si no entra en ningún lado, no cambia nada y devuelve null.
        /// </summary>
        public GridItem Replace(GridItem old, LootItem with, int count = 1)
        {
            if (!items.Contains(old)) return null;
            items.Remove(old);
            GridItem placed = TryPlace(with, old.X, old.Y, false, count) ?? TryPlace(with, old.X, old.Y, true, count) ?? PlaceNew(with, count);
            if (placed == null) items.Add(old);
            return placed;
        }

        private bool FindSpot(int width, int height, GridItem ignore, out int x, out int y)
        {
            for (y = 0; y + height <= Height; y++)
            {
                for (x = 0; x + width <= Width; x++)
                {
                    if (Fits(width, height, x, y, ignore)) return true;
                }
            }
            x = y = -1;
            return false;
        }

        public bool Remove(GridItem item) => items.Remove(item);

        public bool Contains(GridItem item) => items.Contains(item);

        /// <summary>Vacía la grilla y devuelve lo que valía.</summary>
        public int Clear()
        {
            int value = TotalValue;
            items.Clear();
            return value;
        }

        /// <summary>
        /// Mueve un objeto a una celda de otra grilla (o de la misma). Si no entra, no se mueve nada.
        /// </summary>
        public static bool TryMove(GridInventory from, GridItem item, GridInventory to, int x, int y, bool rotated)
        {
            if (from == null || to == null || item == null || !from.Contains(item)) return false;
            // Soltado arriba de una pila del mismo objeto: se suma a esa.
            GridItem under = to.ItemAt(x, y);
            if (under != null && under != item && under.CanStack(item.Item))
            {
                int n = under.Room < item.Count ? under.Room : item.Count;
                under.Count += n;
                from.Take(item, n);
                return true;
            }
            int width = rotated ? item.Item.Height : item.Item.Width;
            int height = rotated ? item.Item.Width : item.Item.Height;
            if (!to.Fits(width, height, x, y, from == to ? item : null)) return false;
            if (from == to)
            {
                item.X = x;
                item.Y = y;
                item.Rotated = rotated;
                return true;
            }
            from.items.Remove(item);
            to.items.Add(new GridItem(item.Item, x, y, rotated, item.Count));
            return true;
        }

        /// <summary>
        /// Pasa el objeto (la pila entera, o lo que entre) a otra grilla en el primer lugar libre (doble clic o barrido).
        /// </summary>
        public static bool TryQuickMove(GridInventory from, GridItem item, GridInventory to)
        {
            if (from == null || to == null || item == null || from == to || !from.Contains(item)) return false;
            int moved = to.Add(item.Item, item.Count);
            if (moved == 0) return false;
            from.Take(item, moved);
            return true;
        }

        /// <summary>Pasa todo lo que entre; devuelve cuántos objetos pasaron.</summary>
        public static int MoveAll(GridInventory from, GridInventory to)
        {
            int moved = 0;
            // Primero los grandes: así entran más cosas.
            var pending = new List<GridItem>(from.items);
            pending.Sort((a, b) => (b.Item.Width * b.Item.Height).CompareTo(a.Item.Width * a.Item.Height));
            foreach (GridItem item in pending)
            {
                if (TryQuickMove(from, item, to)) moved++;
            }
            return moved;
        }
    }
}
