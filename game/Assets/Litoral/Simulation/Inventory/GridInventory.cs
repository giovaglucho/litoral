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

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (GridItem item in items) total += item.Item.Value;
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

        /// <summary>Pone el objeto en ese lugar; null si no entra.</summary>
        public GridItem TryPlace(LootItem item, int x, int y, bool rotated)
        {
            if (!CanPlace(item, x, y, rotated)) return null;
            var placed = new GridItem(item, x, y, rotated);
            items.Add(placed);
            return placed;
        }

        /// <summary>Lo pone en el primer lugar libre (de arriba abajo, de izquierda a derecha; si no, girado).</summary>
        public GridItem TryAutoPlace(LootItem item)
        {
            if (FindSpot(item.Width, item.Height, null, out int x, out int y)) return TryPlace(item, x, y, false);
            if (item.Width != item.Height && FindSpot(item.Height, item.Width, null, out x, out y))
            {
                return TryPlace(item, x, y, true);
            }
            return null;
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
            to.items.Add(new GridItem(item.Item, x, y, rotated));
            return true;
        }

        /// <summary>Pasa el objeto a otra grilla en el primer lugar libre (clic derecho).</summary>
        public static bool TryQuickMove(GridInventory from, GridItem item, GridInventory to)
        {
            if (from == null || to == null || item == null || from == to || !from.Contains(item)) return false;
            if (to.TryAutoPlace(item.Item) == null) return false;
            from.items.Remove(item);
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
