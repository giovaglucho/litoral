using Litoral.Client.Map;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con las calles del barrio si todavía no existe. Después, el asset manda.</summary>
    public static class StreetDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Calles/Calles.asset";

        public static StreetSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<StreetSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Calles");
            settings = ScriptableObject.CreateInstance<StreetSettings>();
            // Calles del barrio de prueba (centro de cada calle; ver tools/blender/barrio_modelo.py).
            settings.StreetXs = new[] { 7.5f, 97.5f, 187.5f, 277.5f, 372f };
            settings.StreetZs = new[] { 7.5f, 97.5f, 187.5f, 277.5f, 367.5f };
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de las calles creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<StreetSettings>(AssetPath);
        }
    }
}
