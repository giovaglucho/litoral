using System.Collections.Generic;
using Litoral.Simulation.Fencing;
using UnityEngine;

namespace Litoral.Client.Fencing
{
    /// <summary>Datos de diseño del reducidor (asset editable en Assets/Litoral/Data/Reducidor).</summary>
    [CreateAssetMenu(menuName = "Litoral/Reducidor", fileName = "Reducidor")]
    public sealed class FenceSettings : ScriptableObject
    {
        [Tooltip("m de la mesa para negociar o juntar la plata")] public float InteractDistance;
        [Tooltip("m/s: más rápido que esto cancela juntar la plata")] public float CancelSpeed;
        [Tooltip("s para juntar la plata de la mesa")] public float CollectSeconds;
        [Tooltip("s entre mudanzas de la camioneta")] public float RelocateSeconds;
        [Tooltip("m: no se muda si el jugador está más cerca")] public float RelocateMinDistance;
        [Tooltip("parte del valor que paga (0 a 1)")] [Range(0f, 1f)] public float PriceRate;
        [Tooltip("celdas de la grilla de lo ofrecido")] public int OfferWidth;
        [Tooltip("celdas de la grilla de lo ofrecido")] public int OfferHeight;
        [Tooltip("$ que paga por cada ficha de la ruleta (de cualquier valor; se cambian en la timba)")] public int ChipPrice;
        [Tooltip("Nombre de cada lugar donde estaciona (en el orden de las marcas Reducidor_1, _2...)")]
        public List<string> SpotNames = new List<string>();

        public FenceTuning ToTuning() => new FenceTuning
        {
            InteractDistance = InteractDistance,
            CancelSpeed = CancelSpeed,
            CollectSeconds = CollectSeconds,
            RelocateSeconds = RelocateSeconds,
            RelocateMinDistance = RelocateMinDistance,
            PriceRate = PriceRate,
            OfferWidth = OfferWidth,
            OfferHeight = OfferHeight,
            ChipPrice = ChipPrice,
        };

        public string SpotName(int index) =>
            index >= 0 && index < SpotNames.Count ? SpotNames[index] : $"lugar {index + 1}";
    }
}
