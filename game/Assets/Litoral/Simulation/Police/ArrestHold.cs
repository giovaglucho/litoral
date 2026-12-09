using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte C: una acción de arresto en curso (esposar, reducir o cortar): quién es el otro y cuánto lleva. Avanza
    /// mientras se mantiene E y el otro está al alcance; si se suelta o se aleja, se corta y vuelve a cero.
    /// </summary>
    public sealed class ArrestHold
    {
        private readonly HoldAction hold;

        public ArrestHold(ArrestKind kind, int target, float seconds)
        {
            Kind = kind;
            Target = target;
            hold = new HoldAction(seconds);
        }

        public ArrestKind Kind { get; }

        /// <summary>Número del otro jugador.</summary>
        public int Target { get; }

        public float Progress => hold.Progress;
        public float Elapsed => hold.Elapsed;

        /// <summary>Un tick: <paramref name="inReach"/> es si el otro sigue al alcance (y la acción sigue valiendo).</summary>
        public HoldResult Tick(bool holding, bool inReach, float deltaTime) => hold.Tick(holding, inReach, deltaTime);
    }
}
