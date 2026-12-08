using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>Datos de diseño del Parador (H3.2): lavado con Cacho, escondite, viaje, mercado negro y ruleta.</summary>
    [CreateAssetMenu(menuName = "Litoral/Parador", fileName = "Parador")]
    public sealed class ParadorSettings : ScriptableObject
    {
        [Tooltip("Parte de lo lavado que se queda Cacho (0,25 = 25 %)")] [Range(0f, 1f)] public float LaunderCommission;
        [Tooltip("$ que entran en el escondite (solo plata)")] public int StashCapacity;
        [Tooltip("s que dura el viaje entre la Ciudad y el Parador")] public float TravelSeconds;
        [Tooltip("m de Cacho para hablarle")] public float InteractDistance;
        [Tooltip("$ que suma o resta cada paso en las ventanas (las flechas)")] public int AmountStep;
        [Tooltip("m alrededor de la punta del Puente (del lado del Cordón) donde se ofrece viajar al Parador")] public float PassOfferRadius;


        [Header("Mercado negro (la computadora): se paga en efectivo")]
        [Tooltip("celdas")] public int MediumBagWidth;
        [Tooltip("celdas")] public int MediumBagHeight;
        [Tooltip("$")] public int MediumBagPrice;
        [Tooltip("celdas")] public int BigBagWidth;
        [Tooltip("celdas")] public int BigBagHeight;
        [Tooltip("$")] public int BigBagPrice;
        [Tooltip("$")] public int LockpicksPrice;
        [Tooltip("Cuánto tardan las ganzúas con el juego comprado (0,7 = 30 % más rápido)")] [Range(0.1f, 1f)] public float LockpicksTimeFactor;

        [Header("Ruleta (la timba): un cero, se apuesta en efectivo")]
        [Tooltip("$ por tiro, sumando todo lo apostado")] public int RouletteMaxBet;
        [Tooltip("Pleno: veces lo apostado que devuelve")] public int StraightPayout;
        [Tooltip("Docena")] public int DozenPayout;
        [Tooltip("Color, par/impar y mitad")] public int EvenMoneyPayout;
        [Tooltip("s que gira la rueda")] public float SpinSeconds;
        [Tooltip("$ ganados desde los que sale el cartel grande")] public int BigWin;
        [Tooltip("$ de cada ficha que se puede elegir")] public int[] Chips;

        public MarketTuning ToMarketTuning() => new MarketTuning
        {
            MediumBagWidth = MediumBagWidth,
            MediumBagHeight = MediumBagHeight,
            MediumBagPrice = MediumBagPrice,
            BigBagWidth = BigBagWidth,
            BigBagHeight = BigBagHeight,
            BigBagPrice = BigBagPrice,
            LockpicksPrice = LockpicksPrice,
            LockpicksTimeFactor = LockpicksTimeFactor,
        };

        public RouletteTuning ToRouletteTuning() => new RouletteTuning
        {
            MaxTotalBet = RouletteMaxBet,
            StraightPayout = StraightPayout,
            DozenPayout = DozenPayout,
            EvenMoneyPayout = EvenMoneyPayout,
            SpinSeconds = SpinSeconds,
            BigWin = BigWin,
        };

        public ParadorTuning ToTuning() => new ParadorTuning
        {
            LaunderCommission = LaunderCommission,
            StashCapacity = StashCapacity,
            TravelSeconds = TravelSeconds,
            InteractDistance = InteractDistance,
        };
    }
}
