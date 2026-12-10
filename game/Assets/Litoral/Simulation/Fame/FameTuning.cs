namespace Litoral.Simulation.Fame
{
    /// <summary>Números de la fama (vienen de un asset de datos, no del código). Los arreglos van del nivel 1 al 5.</summary>
    public sealed class FameTuning
    {
        public const int MaxLevel = 5;
        /// <summary>Tamaño del grupo completo (GDD: grupos de 3).</summary>
        public const int FullGroup = 3;

        /// <summary>Puntos que hay que juntar para llegar a cada nivel (el primero es 0).</summary>
        public float[] PointsForLevel = new float[MaxLevel];
        /// <summary>Puntos por segundo mientras se es ladrón en la Ciudad.</summary>
        public float PointsPerSecond;
        /// <summary>Puntos extra por escaparse de un golpe con algo encima.</summary>
        public float EscapeBonus;
        /// <summary>F3 parte E: puntos por delito (la fama sube por lo que se hace, no por el tiempo): abrir un mueble,
        /// abrir una caja fuerte y cortarle el arresto a otro ladrón.</summary>
        public float ContainerPoints;
        public float SafePoints;
        public float CutPoints;
        /// <summary>Nivel con el que arranca el que juega solo (el GDD pide alto), en pareja y en grupo de 3.</summary>
        public int SoloStartLevel;
        public int PairStartLevel;
        public int GroupStartLevel;
        /// <summary>Lo que el reducidor paga de más, por nivel (1 = igual).</summary>
        public float[] PriceFactor = new float[MaxLevel];
        /// <summary>Lo que el contrabandista paga de más por la carga, por nivel (1 = igual; escala propia, más chica).</summary>
        public float[] CargoPriceFactor = new float[MaxLevel];
        /// <summary>Chance de un objeto extra al abrir un mueble, por nivel (0 a 1).</summary>
        public float[] ExtraLootChance = new float[MaxLevel];
    }
}
