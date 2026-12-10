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
            if (settings != null)
            {
                if (Migrate(settings))
                {
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Litoral] Datos de la fama migrados a la versión {settings.Version}");
                }
                return settings;
            }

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
            Migrate(settings);
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la fama creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<FameSettings>(AssetPath);
        }

        /// <summary>
        /// F3 parte E (versión 2): la fama sube por delitos y no por tiempo (mueble 1, caja fuerte 3, escaparse con botín 6,
        /// cortar un arresto 5; niveles en 0 / 6 / 15 / 28 / 45). Grupos de hasta 3 (invitar a 3 m, 15 s para contestar) y
        /// la visita de 40 min hasta el rastrillaje, con aviso a los 5 min (GDD C1).
        /// </summary>
        private static bool Migrate(FameSettings settings)
        {
            if (settings.Version >= 2) return false;
            settings.PointsForLevel = new[] { 0f, 6f, 15f, 28f, 45f };
            settings.PointsPerSecond = 0f;
            settings.EscapeBonus = 6f;
            settings.ContainerPoints = 1f;
            settings.SafePoints = 3f;
            settings.CutPoints = 5f;
            settings.GroupMaxSize = 3;
            settings.InviteDistance = 3f;
            settings.InviteSeconds = 15f;
            settings.VisitMinutes = 40f;
            settings.VisitWarnMinutes = 5f;
            settings.Version = 2;
            return true;
        }
    }
}
