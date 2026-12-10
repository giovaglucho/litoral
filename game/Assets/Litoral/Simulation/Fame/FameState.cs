using System.Collections.Generic;

namespace Litoral.Simulation.Fame
{
    /// <summary>Fama de un jugador: nivel de 1 a 5 y puntos juntados.</summary>
    public sealed class FameState
    {
        public FameState(FameTuning tuning, int groupSize)
        {
            GroupSize = groupSize < 1 ? 1 : groupSize;
            FameSystem.Reset(this, tuning);
            Events.Clear();
        }

        public FameState(FameTuning tuning, bool solo) : this(tuning, solo ? 1 : FameTuning.FullGroup)
        {
        }

        /// <summary>Cuántos juegan juntos (1 solo, 2 pareja, 3 grupo): cuantos menos, más fama de arranque.</summary>
        public int GroupSize;

        /// <summary>Juega solo (sin grupo).</summary>
        public bool Solo => GroupSize <= 1;
        public int Level = 1;
        public float Points;

        /// <summary>F3 parte E: todavía no sumó nada desde el último arranque (el grupo con que se pone el pasamontañas manda).</summary>
        public bool Fresh = true;

        public readonly List<FameEvent> Events = new List<FameEvent>();
    }
}
