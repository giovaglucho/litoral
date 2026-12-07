using Litoral.Client.Characters;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Crea el asset con los números del movimiento a pie si todavía no existe.
    /// Una vez creado, el asset manda: regenerar no lo pisa.
    /// </summary>
    public static class MovementDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Personajes/MovimientoAPie.asset";

        public static MovementSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Personajes");
            settings = ScriptableObject.CreateInstance<MovementSettings>();
            // Valores iniciales propios de Litoral (se ajustan después en el asset).
            settings.WalkSpeed = 1.5f;
            settings.JogSpeed = 4.6f;
            settings.SprintSpeed = 7f;
            settings.CrouchSpeed = 1.3f;
            settings.AimWalkSpeed = 2f;
            settings.GroundAcceleration = 22f;
            settings.GroundDeceleration = 26f;
            settings.AirAcceleration = 4f;
            settings.TurnSpeed = 600f;
            settings.JumpSpeed = 5.4f;
            settings.Gravity = 18f;
            settings.MaxFallSpeed = 40f;
            settings.GroundStickSpeed = 2f;
            settings.StandingHeight = 1.8f;
            settings.CrouchingHeight = 1.2f;
            settings.Radius = 0.3f;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetPath);
            Debug.Log("[Litoral] Datos de movimiento creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<MovementSettings>(AssetPath);
        }
    }
}
