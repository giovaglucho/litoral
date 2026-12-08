using Litoral.Client.Fame;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números de la fama si todavía no existe. Después, el asset manda.</summary>
    public static class FameDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Fama/Fama.asset";

        public static FameSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FameSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Fama");
            settings = ScriptableObject.CreateInstance<FameSettings>();
            // Un punto por segundo de ladrón en la Ciudad (propio de Litoral). Venta y botín extra como en el género
            // (GDD 3.0 §5): +0 / 10 / 20 / 35 / 50 %; el que juega solo arranca en 4, la pareja en 2 y el grupo en 1.
            // La carga (contrabandista) tiene su escala: +0 / 5 / 10 / 15 / 25 %.
            settings.PointsForLevel = new[] { 0f, 120f, 300f, 600f, 1020f };
            settings.PointsPerSecond = 1f;
            settings.EscapeBonus = 90f;
            settings.SoloStartLevel = 4;
            settings.PairStartLevel = 2;
            settings.GroupStartLevel = 1;
            settings.CargoPriceFactor = new[] { 1f, 1.05f, 1.1f, 1.15f, 1.25f };
            settings.PriceFactor = new[] { 1f, 1.1f, 1.2f, 1.35f, 1.5f };
            settings.ExtraLootChance = new[] { 0f, 0.1f, 0.2f, 0.35f, 0.5f };
            settings.PoliceResponseFactor = new[] { 1f, 0.95f, 0.88f, 0.8f, 0.7f };
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la fama creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<FameSettings>(AssetPath);
        }
    }
}
