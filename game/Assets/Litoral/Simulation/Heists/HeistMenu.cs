using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    /// <summary>Menú chico junto al objeto que tiene enfrente el ladrón (1 a 3 acciones).</summary>
    public sealed class HeistMenu
    {
        public HeistSpotKind Kind;
        /// <summary>Índice del mueble o del empleado (si corresponde; si no, -1).</summary>
        public int Index = -1;
        /// <summary>Dónde se dibuja el menú.</summary>
        public Vec3 Anchor;
        public readonly List<HeistOption> Options = new List<HeistOption>();

        public bool IsEmpty => Kind == HeistSpotKind.None;

        public void Clear()
        {
            Kind = HeistSpotKind.None;
            Index = -1;
            Options.Clear();
        }

        public bool SameTarget(HeistSpotKind kind, int index) => Kind == kind && Index == index;
    }
}
