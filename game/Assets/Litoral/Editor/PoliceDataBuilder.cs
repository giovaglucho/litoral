using Litoral.Client.Police;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números de la policía si todavía no existe. Una vez creado, el asset manda.</summary>
    public static class PoliceDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Policia/Policia.asset";

        public static PoliceSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PoliceSettings>(AssetPath);
            if (settings != null)
            {
                if (Migrate(settings))
                {
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Litoral] Datos de la policía migrados a la versión {settings.Version}");
                }
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Policia");
            settings = ScriptableObject.CreateInstance<PoliceSettings>();
            // GDD §4 y B10: 4 cupos por ciudad, un bolso para lo secuestrado y un tope por turno.
            settings.Slots = 4;
            settings.DeskDistance = 2.2f;
            settings.BagWidth = 4;
            settings.BagHeight = 3;
            settings.ShiftCap = 1000000;
            settings.AlarmMarkMinutes = 5f;
            settings.AlarmRadius = 45f;
            Migrate(settings);
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la policía creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<PoliceSettings>(AssetPath);
        }

        /// <summary>Completa lo que agregó cada versión. Devuelve si cambió algo.</summary>
        private static bool Migrate(PoliceSettings settings)
        {
            if (settings.Version >= 3) return false;
            if (settings.Version < 2) MigrateArrest(settings);
            // F3 parte D (GDD §4 y B11): coima de a $ 10.000 hasta $ 200.000; refuerzo +25 % por 15 min; barrera un rato.
            settings.BribeStep = 10000;
            settings.BribeMax = 200000;
            settings.BribeAnswerSeconds = 10f;
            settings.BribeOffers = 2;
            settings.ReinforceBelow = 2;
            settings.ReinforceBonus = 0.25f;
            settings.ReinforceMinutes = 15f;
            settings.BarrierDistance = 2.5f;
            settings.BarrierSeconds = 60f;
            settings.BarrierCooldown = 180f;
            settings.Version = 3;
            return true;
        }

        private static void MigrateArrest(PoliceSettings settings)
        {
            // F3 parte C, el arresto (GDD §4 "Pagos del policía": arresto $ 9.000–15.000, secuestro $ 4.000, "¡rendite!" +20 % por 20 s).
            settings.ReachDistance = 1.8f;
            settings.CuffSeconds = 2f;
            settings.ReduceSeconds = 5f;
            settings.HandoverSeconds = 10f;
            settings.CutSeconds = 3f;
            settings.OrderRange = 15f;
            settings.OrderSeconds = 20f;
            settings.OrderBonus = 0.2f;
            settings.OrderCooldown = 4f;
            settings.ArrestPayMin = 9000;
            settings.ArrestPayMax = 15000;
            settings.SeizePay = 4000;
            settings.Version = 2;
        }
    }
}
