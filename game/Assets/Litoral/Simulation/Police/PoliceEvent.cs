namespace Litoral.Simulation.Police
{
    public readonly struct PoliceEvent
    {
        public readonly PoliceEventKind Kind;
        /// <summary>Qué policía (índice), o -1.</summary>
        public readonly int Officer;

        public PoliceEvent(PoliceEventKind kind, int officer = -1)
        {
            Kind = kind;
            Officer = officer;
        }

        public override string ToString() => Officer >= 0 ? $"{Kind}({Officer})" : Kind.ToString();
    }
}
