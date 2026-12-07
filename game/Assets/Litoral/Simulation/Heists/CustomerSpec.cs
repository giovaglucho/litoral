using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    public sealed class CustomerSpec
    {
        public Vec3 Position;
        public float FacingYaw;
        public int Room;
        /// <summary>Sale corriendo a avisar (si no, se tira al piso).</summary>
        public bool Flees;
    }
}
