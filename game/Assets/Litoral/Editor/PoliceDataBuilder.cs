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
            if (settings != null) return settings;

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
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la policía creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<PoliceSettings>(AssetPath);
        }
    }
}
