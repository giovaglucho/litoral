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
            settings.JogSpeed = 4f;
            settings.SprintSpeed = 5.9f;
            settings.CrouchSpeed = 2.8f;
            settings.AimWalkSpeed = 2f;
            settings.GroundAcceleration = 16f;
            settings.GroundDeceleration = 15f;
            settings.AirAcceleration = 4f;
            settings.TurnSpeed = 600f;
            // MB.3: medido jugando un juego del género (sesión 12), adaptado.
            settings.SprintMaxAngle = 45f;
            settings.BackwardFactor = 0.85f;
            settings.CrouchAcceleration = 2.8f;
            settings.TurnInPlaceSpeed = 420f;
            settings.TurnInPlaceAngle = 30f;
            settings.TurnInPlaceBelowSpeed = 0.5f;
            settings.LandingSeconds = 0.3f;
            settings.LandingCameraDip = 0.12f;
            settings.JumpSpeed = 3.8f;
            settings.Gravity = 12.3f;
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
