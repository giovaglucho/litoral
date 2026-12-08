using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Datos de diseño del movimiento a pie (asset editable en Assets/Litoral/Data).
    /// Se traducen a <see cref="MovementTuning"/> para la simulación.
    /// </summary>
    [CreateAssetMenu(menuName = "Litoral/Movimiento a pie", fileName = "MovimientoAPie")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Velocidades (m/s)")]
        public float WalkSpeed;
        public float JogSpeed;
        public float SprintSpeed;
        public float CrouchSpeed;
        public float AimWalkSpeed;

        [Header("Control")]
        [Tooltip("m/s² al acelerar en el piso")] public float GroundAcceleration;
        [Tooltip("m/s² al frenar en el piso")] public float GroundDeceleration;
        [Tooltip("m/s² de control en el aire")] public float AirAcceleration;
        [Tooltip("grados por segundo")] public float TurnSpeed;

        [Header("Direcciones y arranque")]
        [Tooltip("Shift corre solo hasta este ángulo de donde mira la cámara (grados; 0 = para cualquier lado)")] public float SprintMaxAngle;
        [Tooltip("fracción de la velocidad yendo hacia la cámara (0 = igual que adelante)")] public float BackwardFactor;
        [Tooltip("m/s² al arrancar agachado (0 = igual que parado)")] public float CrouchAcceleration;
        [Tooltip("grados por segundo al girar en el lugar antes de arrancar (0 = no gira primero)")] public float TurnInPlaceSpeed;
        [Tooltip("gira en el lugar mientras le falten más de estos grados")] public float TurnInPlaceAngle;
        [Tooltip("m/s: por debajo, cuenta como casi quieto")] public float TurnInPlaceBelowSpeed;

        [Header("Aterrizaje (presentación)")]
        [Tooltip("segundos que dura la hundida al caer")] public float LandingSeconds;
        [Tooltip("metros que baja la cámara al caer")] public float LandingCameraDip;

        [Header("Salto y caída")]
        [Tooltip("m/s hacia arriba al saltar")] public float JumpSpeed;
        [Tooltip("m/s²")] public float Gravity;
        [Tooltip("m/s")] public float MaxFallSpeed;
        [Tooltip("m/s hacia abajo para seguir pegado al piso")] public float GroundStickSpeed;

        [Header("Cuerpo (m)")]
        public float StandingHeight;
        public float CrouchingHeight;
        public float Radius;

        public MovementTuning ToTuning() => new MovementTuning
        {
            WalkSpeed = WalkSpeed,
            JogSpeed = JogSpeed,
            SprintSpeed = SprintSpeed,
            CrouchSpeed = CrouchSpeed,
            AimWalkSpeed = AimWalkSpeed,
            GroundAcceleration = GroundAcceleration,
            GroundDeceleration = GroundDeceleration,
            AirAcceleration = AirAcceleration,
            TurnSpeed = TurnSpeed,
            SprintMaxAngle = SprintMaxAngle,
            BackwardFactor = BackwardFactor,
            CrouchAcceleration = CrouchAcceleration,
            TurnInPlaceSpeed = TurnInPlaceSpeed,
            TurnInPlaceAngle = TurnInPlaceAngle,
            TurnInPlaceBelowSpeed = TurnInPlaceBelowSpeed,
            JumpSpeed = JumpSpeed,
            Gravity = Gravity,
            MaxFallSpeed = MaxFallSpeed,
            GroundStickSpeed = GroundStickSpeed,
            StandingHeight = StandingHeight,
            CrouchingHeight = CrouchingHeight,
        };
    }
}
