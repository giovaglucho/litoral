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
            JumpSpeed = JumpSpeed,
            Gravity = Gravity,
            MaxFallSpeed = MaxFallSpeed,
            GroundStickSpeed = GroundStickSpeed,
            StandingHeight = StandingHeight,
            CrouchingHeight = CrouchingHeight,
        };
    }
}
