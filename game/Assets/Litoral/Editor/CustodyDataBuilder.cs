using Litoral.Client.Custody;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset de la rendición, el derribo y la reaparición si todavía no existe. Después, el asset manda.</summary>
    public static class CustodyDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Custodia/Custodia.asset";

        public static CustodySettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CustodySettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Custodia");
            settings = ScriptableObject.CreateInstance<CustodySettings>();
            // Valores iniciales propios de Litoral, a ajustar jugando (los de la clase).
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la custodia creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<CustodySettings>(AssetPath);
        }
    }
}
