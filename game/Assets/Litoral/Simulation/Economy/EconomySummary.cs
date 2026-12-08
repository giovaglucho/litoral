namespace Litoral.Simulation.Economy
{
    /// <summary>Resumen de muchas tiradas: promedio, percentiles 10 / 50 / 90 y la mejor.</summary>
    public sealed class EconomySummary
    {
        public float Mean;
        public int P10;
        public int Median;
        public int P90;
        public int Max;
    }
}
