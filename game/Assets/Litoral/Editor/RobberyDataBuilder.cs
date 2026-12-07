using Litoral.Client.Robo;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Crea el asset con los números del golpe chico si todavía no existe.
    /// Una vez creado, el asset manda: regenerar no lo pisa.
    /// </summary>
    public static class RobberyDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Robo/GolpeKiosco.asset";

        public static RobberySettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RobberySettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Robo");
            settings = ScriptableObject.CreateInstance<RobberySettings>();
            // Valores iniciales propios de Litoral, pensados para un golpe de alrededor de un minuto (GDD §3).
            settings.InteractDistance = 1.3f;
            settings.CancelSpeed = 0.6f;
            settings.PanelTamperSeconds = 6f;
            settings.RegisterOpenSeconds = 5f;
            settings.RegisterCash = 18500;
            settings.AlarmCountdownSeconds = 12f;
            settings.EmployeeReactionSeconds = 4f;
            settings.AimControlDistance = 8f;
            settings.AimControlConeDegrees = 22f;
            settings.PoliceResponseSeconds = 15f;
            settings.OfficerSprintSpeed = 7.4f;
            settings.ArrestDistance = 1.4f;
            settings.ArrestSeconds = 1f;
            settings.EscapeDistance = 45f;
            settings.LoseDistance = 22f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos del golpe creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<RobberySettings>(AssetPath);
        }
    }
}
