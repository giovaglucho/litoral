using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    public sealed class EmployeeSpec
    {
        public Vec3 Position;
        public float FacingYaw;
        /// <summary>Índice del ambiente donde trabaja (reacciona cuando el ladrón entra ahí).</summary>
        public int Room;
        /// <summary>Tiene la llave de la caja fuerte (el encargado).</summary>
        public bool HasKey;
    }
}
