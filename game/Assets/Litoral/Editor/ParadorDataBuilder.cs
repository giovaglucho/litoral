using Litoral.Client.Parador;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    public static class ParadorDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Parador/Parador.asset";

        /// <summary>
        /// 2: tarea 2 de la sesión 19 (ganzúa de un solo uso, ruleta por tiradas). 3: tarea 3 (ruleta con fichas).
        /// 4: sesión 21 (A8), la ficha de $ 25.000 es épica violeta (el épico rosa ya no existe).
        /// </summary>
        private const int CurrentVersion = 4;

        public static ParadorSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ParadorSettings>(AssetPath);
            if (settings != null)
            {
                if (settings.MediumBagWidth == 0)
                {
                    FillPartB(settings);
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Litoral] Datos del Parador: se agregaron el mercado negro y la ruleta");
                }
                if (settings.DataVersion < CurrentVersion)
                {
                    if (settings.DataVersion < 2) FillVersion2(settings);
                    if (settings.DataVersion < 3) FillVersion3(settings);
                    else FillChipRarities(settings);
                    settings.DataVersion = CurrentVersion;
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Litoral] Datos del Parador: versión " + CurrentVersion);
                }
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Parador");
            settings = ScriptableObject.CreateInstance<ParadorSettings>();
            // Valores de la propuesta aprobada (sesión 18): el supervisor los puede ajustar más adelante.
            settings.StashCapacity = 150000;
            settings.TravelSeconds = 2f;
            settings.InteractDistance = 1.8f;
            settings.AmountStep = 1000;
            settings.PassOfferRadius = 45f;
            FillPartB(settings);
            FillVersion2(settings);
            FillVersion3(settings);
            settings.DataVersion = CurrentVersion;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del Parador creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<ParadorSettings>(AssetPath);
        }

        /// <summary>Parte B (sesión 18): mercado negro y ruleta, con los números de la propuesta aprobada.</summary>
        private static void FillPartB(ParadorSettings settings)
        {
            settings.MediumBagWidth = 6;
            settings.MediumBagHeight = 4;
            settings.MediumBagPrice = 5000;
            settings.BigBagWidth = 7;
            settings.BigBagHeight = 5;
            settings.BigBagPrice = 15000;
            settings.LockpicksPrice = 2500;
            settings.StraightPayout = 36;
            settings.DozenPayout = 3;
            settings.EvenMoneyPayout = 2;
            settings.SpinSeconds = 5f;
            settings.BigWin = 100000;
            settings.Chips = new[] { 500, 1000, 5000 };
        }

        /// <summary>
        /// Sesión 19 (tarea 2, aprobada): la ganzúa es un objeto de la mochila de un solo uso ($ 100 cada una, como en el
        /// género, que la vende a 40–99; el reducidor paga la mitad; 20 por casilla, de a 5 con Ctrl) y la ruleta gira sola
        /// por tiradas de 40 s (35 de apuestas y 5 girando), sin tope.
        /// </summary>
        private static void FillVersion2(ParadorSettings settings)
        {
            settings.LockpicksPrice = 100;
            settings.LockpickValue = 50;
            settings.LockpickStack = 20;
            settings.LockpickBulk = 5;
            settings.RouletteBettingSeconds = 35f;
            settings.SpinSeconds = 5f;
        }

        /// <summary>
        /// Sesión 19 (tarea 3, aprobada): la ruleta se juega solo con fichas, como en el género (medido en la grabación y en
        /// las guías): fichas de $ 1.000, 5.000, 25.000, 50.000 y 100.000 (común a exótica), 100 por casilla, cambio 1 a 1;
        /// tiradas de 43 s (20 de apuestas, 15 de giro, 8 de resultado); tope de $ 200.000 por lugar del tablero.
        /// </summary>
        private static void FillVersion3(ParadorSettings settings)
        {
            settings.Chips = new[] { 1000, 5000, 25000, 50000, 100000 };
            FillChipRarities(settings);
            settings.ChipStack = 100;
            settings.RouletteBettingSeconds = 20f;
            settings.SpinSeconds = 15f;
            settings.RouletteResultSeconds = 8f;
            settings.RouletteMaxBet = 200000;
        }

        /// <summary>Fichas común, poco común, épica (violeta), legendaria y exótica (A8).</summary>
        private static void FillChipRarities(ParadorSettings settings)
        {
            settings.ChipRarities = new[]
            {
                Litoral.Simulation.Inventory.ItemRarity.Common, Litoral.Simulation.Inventory.ItemRarity.Uncommon,
                Litoral.Simulation.Inventory.ItemRarity.Epic, Litoral.Simulation.Inventory.ItemRarity.Legendary,
                Litoral.Simulation.Inventory.ItemRarity.Exotic,
            };
        }
    }
}
