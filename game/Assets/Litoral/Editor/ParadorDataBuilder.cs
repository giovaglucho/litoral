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
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Parador");
            settings = ScriptableObject.CreateInstance<ParadorSettings>();
            // Valores de la propuesta aprobada (sesión 18): el supervisor los puede ajustar más adelante.
            settings.LaunderCommission = 0.25f;
            settings.StashCapacity = 150000;
            settings.TravelSeconds = 2f;
            settings.InteractDistance = 1.8f;
            settings.AmountStep = 1000;
            settings.PassOfferRadius = 45f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del Parador creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<ParadorSettings>(AssetPath);
        }
    }
}
