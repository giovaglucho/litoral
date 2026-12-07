using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    /// <summary>Un mueble que se puede abrir: caja registradora, vitrina, gabinete o caja fuerte.</summary>
    public sealed class FixtureSpec
    {
        public string Id;
        /// <summary>Register, DisplayCase, Cabinet o Safe.</summary>
        public HeistSpotKind Kind;
        /// <summary>Dónde se para el ladrón para usarlo.</summary>
        public Vec3 Position;
        public LootContents Loot = new LootContents();
        /// <summary>Tamaño de la grilla del mueble (celdas).</summary>
        public int GridWidth = 4;
        public int GridHeight = 3;
    }
}
