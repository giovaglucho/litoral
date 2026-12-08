using System.Collections.Generic;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Trash
{
    /// <summary>Un contenedor de basura en la vereda: su grilla, lo que todavía está tapado y cuándo se vuelve a llenar.</summary>
    public sealed class TrashBin
    {
        public TrashBin(string id, Vec3 position, int width, int height)
        {
            Id = id;
            Position = position;
            Grid = new GridInventory(width, height);
        }

        public string Id { get; }
        public Vec3 Position { get; }
        public GridInventory Grid { get; }

        /// <summary>Lo que todavía no se reveló, en el orden en que se va a revelar.</summary>
        public readonly List<GridItem> Hidden = new List<GridItem>();

        /// <summary>Alguien ya lo abrió desde que se llenó (corre el tiempo para volver a llenarse).</summary>
        public bool Touched;

        /// <summary>Segundo (del reloj del sistema) en que se vuelve a llenar.</summary>
        public double RefillAt;

        public bool IsHidden(GridItem item) => Hidden.Contains(item);

        /// <summary>Lleno: no lo tocó nadie o todavía le queda algo adentro.</summary>
        public bool HasLoot => !Touched || Grid.Count > 0;
    }
}
