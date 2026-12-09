using System.Collections.Generic;
using Litoral.Client.Fencing;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números del reducidor si todavía no existe. Después, el asset manda.</summary>
    public static class FenceDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Reducidor/Reducidor.asset";

        public static FenceSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FenceSettings>(AssetPath);
            if (settings != null)
            {
                if (settings.ChipPrice == 0)
                {
                    // Sesión 19: las fichas de la ruleta valen $ 10 cada una para el reducidor, como en el género.
                    settings.ChipPrice = 10;
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Litoral] Datos del reducidor: precio de las fichas");
                }
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Reducidor");
            settings = ScriptableObject.CreateInstance<FenceSettings>();
            // Valores iniciales propios de Litoral (GDD §10): paga poco, atiende rápido y cobra con exposición.
            settings.InteractDistance = 1.6f;
            settings.CancelSpeed = 0.6f;
            settings.CollectSeconds = 4f;
            settings.RelocateSeconds = 240f;
            settings.RelocateMinDistance = 70f;
            settings.PriceRate = 1f; // paga el precio de la etiqueta, como en el género (más el bono de la fama)
            settings.OfferWidth = 6;
            settings.OfferHeight = 4;
            settings.ChipPrice = 10;
            settings.SpotNames = new List<string>
            {
                "en una esquina del centro",
                "en el borde oeste, junto a los galpones",
                "abajo, en el paseo del río",
            };
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del reducidor creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<FenceSettings>(AssetPath);
        }
    }
}
