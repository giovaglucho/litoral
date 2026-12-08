using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>Datos de diseño del Parador (H3.2): lavado con Cacho, escondite y viaje.</summary>
    [CreateAssetMenu(menuName = "Litoral/Parador", fileName = "Parador")]
    public sealed class ParadorSettings : ScriptableObject
    {
        [Tooltip("Parte de lo lavado que se queda Cacho (0,25 = 25 %)")] [Range(0f, 1f)] public float LaunderCommission;
        [Tooltip("$ que entran en el escondite (solo plata)")] public int StashCapacity;
        [Tooltip("s que dura el viaje entre la Ciudad y el Parador")] public float TravelSeconds;
        [Tooltip("m de Cacho para hablarle")] public float InteractDistance;
        [Tooltip("$ que suma o resta cada paso en las ventanas (las flechas)")] public int AmountStep;
        [Tooltip("m alrededor de la punta del Puente (del lado del Cordón) donde se ofrece viajar al Parador")] public float PassOfferRadius;

        public ParadorTuning ToTuning() => new ParadorTuning
        {
            LaunderCommission = LaunderCommission,
            StashCapacity = StashCapacity,
            TravelSeconds = TravelSeconds,
            InteractDistance = InteractDistance,
        };
    }
}
