using Litoral.Client.Parador;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    public static class ParadorDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Parador/Parador.asset";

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
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Parador");
            settings = ScriptableObject.CreateInstance<ParadorSettings>();
            // Valores de la propuesta aprobada (sesión 18): el supervisor los puede ajustar más adelante.
            settings.LaunderCommission = 0.25f;
            settings.StashCapacity = 150000;
            settings.TravelSeconds = 2f;
            settings.InteractDistance = 1.8f;
            settings.AmountStep = 1000;
            settings.PassOfferRadius = 45f;
            FillPartB(settings);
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
            settings.LockpicksTimeFactor = 0.7f;
            settings.RouletteMaxBet = 10000;
            settings.StraightPayout = 36;
            settings.DozenPayout = 3;
            settings.EvenMoneyPayout = 2;
            settings.SpinSeconds = 5f;
            settings.BigWin = 100000;
            settings.Chips = new[] { 500, 1000, 5000 };
        }
    }
}
