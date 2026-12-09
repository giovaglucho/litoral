using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;

namespace Litoral.Net
{
    /// <summary>
    /// Lo que el servidor necesita para llevar el rol de cada jugador (F2): los pasos a la Ciudad, los tiempos del
    /// pasamontañas y dónde no se lo puede poner (el Parador, zona segura).
    /// </summary>
    public sealed class RoleRules
    {
        public RoleRules(RoleTuning tuning, IReadOnlyList<CityPass> passes, Func<Vec3, bool> maskBlocked = null)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Passes = passes ?? throw new ArgumentNullException(nameof(passes));
            MaskBlocked = maskBlocked ?? (_ => false);
        }

        public RoleTuning Tuning { get; }
        public IReadOnlyList<CityPass> Passes { get; }
        public Func<Vec3, bool> MaskBlocked { get; }

        /// <summary>Si el punto está del lado de la Ciudad de todos los pasos.</summary>
        public bool InCity(Vec3 point)
        {
            foreach (CityPass pass in Passes)
            {
                if (pass.IsOutside(point)) return false;
            }
            return Passes.Count > 0;
        }
    }
}
