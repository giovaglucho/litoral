namespace Litoral.Simulation.Heists
{
    /// <summary>Lo que pide el ladrón en un tick (apuntar viene del movimiento).</summary>
    public struct HeistInput
    {
        /// <summary>Qué acción del menú mantiene apretada (0 = la primera), o -1 si ninguna.</summary>
        public int HeldOption;

        public static HeistInput None => new HeistInput { HeldOption = -1 };
    }
}
