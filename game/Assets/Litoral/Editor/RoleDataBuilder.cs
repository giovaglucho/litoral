using Litoral.Client.Roles;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Crea el asset con los números de los roles si todavía no existe.
    /// Una vez creado, el asset manda: regenerar no lo pisa.
    /// </summary>
    public static class RoleDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Roles/Roles.asset";

        public static RoleSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RoleSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Roles");
            settings = ScriptableObject.CreateInstance<RoleSettings>();
            // Valores iniciales propios: ponérselo lleva un momento (se nota y se puede interrumpir).
            settings.MaskOnSeconds = 3f;      // MB.3: con animación, como en el género
            settings.MaskOffSeconds = 1.0f;
            settings.CancelSpeed = 0.6f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de los roles creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<RoleSettings>(AssetPath);
        }
    }
}
