namespace Litoral.Simulation.Heists
{
    /// <summary>Lo que pide el ladrón en un tick (apuntar viene del movimiento).</summary>
    public struct HeistInput
    {
        /// <summary>Qué acción del menú mantiene apretada (0 = la primera), o -1 si ninguna.</summary>
        public int HeldOption;

        /// <summary>Efecto de la fama: multiplica el tiempo que tarda en llegar la policía (0 = sin efecto).</summary>
        public float PoliceResponseFactor;

        /// <summary>Efecto de la fama: chance (0 a 1) de encontrar un objeto extra al abrir un mueble.</summary>
        public float ExtraLootChance;

        public static HeistInput None => new HeistInput { HeldOption = -1 };
    }
}
