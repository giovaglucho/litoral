using Litoral.Client.Police;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números de la policía IA si todavía no existe. Después, el asset manda.</summary>
    public static class PoliceDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Policia/Policia.asset";

        public static PoliceSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PoliceSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Policia");
            settings = ScriptableObject.CreateInstance<PoliceSettings>();
            // Valores iniciales propios de Litoral, a ajustar jugando.
            settings.PatrollersByFame = new[] { 1, 2, 2, 3, 3 };
            settings.Officers = 6;
            settings.SprintSpeed = 6f;            // MB.3: apenas más rápido que el ladrón (5,9): hay que cortar la línea de vista
            settings.ViewDistance = 45f;
            settings.ViewHalfAngle = 60f;
            settings.NoticeDistance = 5f;
            settings.NoticeSeconds = 1f;
            settings.CrouchViewFactor = 0.55f;
            settings.EyeHeight = 1.6f;
            settings.ChaseAnyRobber = true;
            settings.LoseSightSeconds = 4f;
            settings.SearchSeconds = 20f;
            settings.BackupDistance = 160f;
            settings.ArrestDistance = 1.4f;
            settings.ArrestSeconds = 2.5f;     // MB.3: esposar lleva 2,5 s con animación
            settings.RadioDelaySeconds = 6f;
            settings.ArrivalDistance = 12f;
            // Calles del barrio de prueba (centro de cada calle; ver tools/blender/barrio_modelo.py).
            settings.StreetXs = new[] { 7.5f, 97.5f, 187.5f, 277.5f, 372f };
            settings.StreetZs = new[] { 7.5f, 97.5f, 187.5f, 277.5f, 367.5f };
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la policía creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<PoliceSettings>(AssetPath);
        }
    }
}
