using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>Datos de diseño del Parador (H3.2): Cacho y su escondite, viaje, mercado negro y ruleta.</summary>
    [CreateAssetMenu(menuName = "Litoral/Parador", fileName = "Parador")]
    public sealed class ParadorSettings : ScriptableObject
    {
        [Tooltip("Versión de los datos (el generador de editor actualiza los viejos)")] public int DataVersion;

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
        [Tooltip("$ cada ganzúa (de un solo uso; va a la mochila)")] public int LockpicksPrice;
        [Tooltip("$ que paga el reducidor por cada ganzúa")] public int LockpickValue;
        [Tooltip("Ganzúas que entran en una casilla de la mochila")] public int LockpickStack;
        [Tooltip("Ganzúas que se compran de una vez con Ctrl + clic")] public int LockpickBulk;

        [Header("Ruleta (la timba): un cero, se juega solo con fichas (objetos de la mochila, se cambian 1 a 1)")]
        [Tooltip("s con las apuestas abiertas en cada tirada (la mesa gira sola)")] public float RouletteBettingSeconds;
        [Tooltip("s que se ve el resultado (se marca y se paga) antes de limpiar el tablero")] public float RouletteResultSeconds;
        [Tooltip("$ máximos en un mismo lugar del tablero")] public int RouletteMaxBet;
        [Tooltip("Fichas que entran en una casilla de la mochila")] public int ChipStack;
        [Tooltip("Rareza (color) de cada ficha, en el orden de Chips")] public Litoral.Simulation.Inventory.ItemRarity[] ChipRarities;
        [Tooltip("Pleno: veces lo apostado que devuelve")] public int StraightPayout;
        [Tooltip("Docena")] public int DozenPayout;
        [Tooltip("Color, par/impar y mitad")] public int EvenMoneyPayout;
        [Tooltip("s que gira la rueda")] public float SpinSeconds;
        [Tooltip("$ ganados desde los que sale el cartel grande")] public int BigWin;
        [Tooltip("$ de cada ficha, de la más chica a la más grande")] public int[] Chips;

        public MarketTuning ToMarketTuning() => new MarketTuning
        {
            MediumBagWidth = MediumBagWidth,
            MediumBagHeight = MediumBagHeight,
            MediumBagPrice = MediumBagPrice,
            BigBagWidth = BigBagWidth,
            BigBagHeight = BigBagHeight,
            BigBagPrice = BigBagPrice,
            LockpickPrice = LockpicksPrice,
            LockpickValue = LockpickValue,
            LockpickStack = LockpickStack,
            LockpickBulk = LockpickBulk,
        };

        public RouletteTuning ToRouletteTuning() => new RouletteTuning
        {
            BettingSeconds = RouletteBettingSeconds,
            StraightPayout = StraightPayout,
            DozenPayout = DozenPayout,
            EvenMoneyPayout = EvenMoneyPayout,
            SpinSeconds = SpinSeconds,
            ResultSeconds = RouletteResultSeconds,
            BigWin = BigWin,
            MaxBet = RouletteMaxBet,
            ChipValues = Chips,
            ChipRarities = ChipRarities,
            ChipStack = ChipStack,
        };

        public ParadorTuning ToTuning() => new ParadorTuning
        {
            StashCapacity = StashCapacity,
            TravelSeconds = TravelSeconds,
            InteractDistance = InteractDistance,
        };
    }
}
