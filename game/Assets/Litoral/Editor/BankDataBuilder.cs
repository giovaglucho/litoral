using Litoral.Client.Banking;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números del banco si todavía no existe. Después, el asset manda.</summary>
    public static class BankDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Banco/Banco.asset";

        public static BankSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<BankSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Banco");
            settings = ScriptableObject.CreateInstance<BankSettings>();
            // Valores iniciales propios de Litoral (GDD §10): abrir la cuenta es barato: el mínimo es más o menos media caja registradora del kiosco.
            settings.InteractDistance = 1.4f;
            settings.CancelSpeed = 0.6f;
            settings.OpeningMinimum = 10000;
            settings.OpenSeconds = 5f;
            settings.WithdrawAmount = 5000;
            settings.WithdrawSeconds = 3f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del banco creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<BankSettings>(AssetPath);
        }
    }
}
