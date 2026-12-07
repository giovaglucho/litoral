using System.Collections.Generic;

namespace Litoral.Simulation.Fame
{
    /// <summary>Fama de un jugador: nivel de 1 a 5 y puntos juntados.</summary>
    public sealed class FameState
    {
        public FameState(FameTuning tuning, bool solo)
        {
            Solo = solo;
            FameSystem.Reset(this, tuning);
            Events.Clear();
        }

        /// <summary>Juega solo (sin grupo): arranca con más fama.</summary>
        public bool Solo;
        public int Level = 1;
        public float Points;

        public readonly List<FameEvent> Events = new List<FameEvent>();
    }
}
