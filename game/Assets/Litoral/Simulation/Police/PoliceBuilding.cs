using System;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>Un edificio al que la policía puede entrar: cómo saber si alguien está adentro y dónde está la puerta.</summary>
    public sealed class PoliceBuilding
    {
        public readonly Func<Vec3, bool> IsInside;
        public readonly Vec3 DoorOutside;
        public readonly Vec3 DoorInside;

        public PoliceBuilding(Func<Vec3, bool> isInside, Vec3 doorOutside, Vec3 doorInside)
        {
            IsInside = isInside ?? throw new ArgumentNullException(nameof(isInside));
            DoorOutside = doorOutside;
            DoorInside = doorInside;
        }
    }
}
