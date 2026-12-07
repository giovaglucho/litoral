using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Heists
{
    public sealed class EmployeeRuntime
    {
        public EmployeeState State = EmployeeState.Calm;
        /// <summary>Segundos que lleva el ladrón en su ambiente sin apuntarle.</summary>
        public float Exposure;
        /// <summary>Ya apretó el botón de pánico (aunque después levante las manos).</summary>
        public bool PressedPanic;
        public bool GaveKey;
    }
}
