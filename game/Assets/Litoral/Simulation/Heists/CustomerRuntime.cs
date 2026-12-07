using Litoral.Simulation.Characters;

namespace Litoral.Simulation.Heists
{
    public sealed class CustomerRuntime
    {
        public CustomerState State = CustomerState.Browsing;
        /// <summary>Dónde está y cómo se mueve (para dibujarlo).</summary>
        public CharacterState Body;
        /// <summary>Próximo punto del camino de huida.</summary>
        public int Waypoint;
        /// <summary>Segundos desde que se asustó.</summary>
        public float Scared;
    }
}
