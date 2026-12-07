using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.World
{
    /// <summary>
    /// Sigue a un personaje y avisa cuando cruza un Paso. Sabe si está en la Ciudad o en el Cordón.
    /// Se llama una vez por tick con la posición nueva.
    /// </summary>
    public sealed class PassWatcher
    {
        private readonly IReadOnlyList<CityPass> passes;
        private Vec3 last;

        public PassWatcher(IReadOnlyList<CityPass> passes, Vec3 start, bool inCity)
        {
            this.passes = passes;
            last = start;
            InCity = inCity;
        }

        public bool InCity { get; private set; }

        /// <summary>El Paso del último cruce (null si todavía no cruzó ninguno).</summary>
        public CityPass LastPass { get; private set; }

        public PassCrossingKind Update(Vec3 position)
        {
            Vec3 from = last;
            last = position;
            foreach (CityPass pass in passes)
            {
                int crossing = pass.Crossing(from, position);
                if (crossing > 0 && InCity)
                {
                    InCity = false;
                    LastPass = pass;
                    return PassCrossingKind.LeftCity;
                }
                if (crossing < 0 && !InCity)
                {
                    InCity = true;
                    LastPass = pass;
                    return PassCrossingKind.EnteredCity;
                }
            }
            return PassCrossingKind.None;
        }

        /// <summary>Reubica al personaje sin contar un cruce (reaparecer, cambiar de escena).</summary>
        public void Teleport(Vec3 position, bool inCity)
        {
            last = position;
            InCity = inCity;
        }
    }
}
