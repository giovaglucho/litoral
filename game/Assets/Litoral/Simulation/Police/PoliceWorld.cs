using System;
using System.Collections.Generic;

namespace Litoral.Simulation.Police
{
    /// <summary>Lo que la policía sabe de la Ciudad: las calles, qué se ve desde dónde y los edificios con puerta.</summary>
    public sealed class PoliceWorld
    {
        public readonly StreetGraph Streets;
        public readonly ISightLine Sight;
        public readonly List<PoliceBuilding> Buildings = new List<PoliceBuilding>();

        public PoliceWorld(StreetGraph streets, ISightLine sight)
        {
            Streets = streets ?? throw new ArgumentNullException(nameof(streets));
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
        }
    }
}
