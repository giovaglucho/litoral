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
            // Valores iniciales (GDD 3.0 §10): abrir la cuenta cuesta $ 5.000 en efectivo, como en el género; la cuenta abre en cero.
            settings.InteractDistance = 1.4f;
            settings.CancelSpeed = 0.6f;
            settings.OpeningCost = 5000;
            settings.ConfirmSeconds = 8f;
            settings.WithdrawAmount = 5000;
            settings.WithdrawSeconds = 3f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del banco creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<BankSettings>(AssetPath);
        }
    }
}
