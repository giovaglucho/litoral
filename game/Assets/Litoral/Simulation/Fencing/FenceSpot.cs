using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Fencing
{
    /// <summary>Un lugar donde puede estacionar la camioneta del reducidor.</summary>
    public sealed class FenceSpot
    {
        /// <summary>Nombre para mostrar ("frente a la plaza").</summary>
        public string Name;
        /// <summary>Dónde se para el jugador, frente a la mesa.</summary>
        public Vec3 Table;
    }
}
