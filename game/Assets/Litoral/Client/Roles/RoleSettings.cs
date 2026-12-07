using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Roles
{
    /// <summary>Datos de diseño de los roles (asset editable en Assets/Litoral/Data/Roles).</summary>
    [CreateAssetMenu(menuName = "Litoral/Roles", fileName = "Roles")]
    public sealed class RoleSettings : ScriptableObject
    {
        [Tooltip("s manteniendo la tecla para ponerse el pasamontañas")] public float MaskOnSeconds;
        [Tooltip("s manteniendo la tecla para sacárselo")] public float MaskOffSeconds;
        [Tooltip("m/s: moverse más rápido cancela la acción")] public float CancelSpeed;

        public RoleTuning ToTuning() => new RoleTuning
        {
            MaskOnSeconds = MaskOnSeconds,
            MaskOffSeconds = MaskOffSeconds,
            CancelSpeed = CancelSpeed,
        };
    }
}
