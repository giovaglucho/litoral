using Litoral.Simulation.Movement;
using UnityEngine;

namespace Litoral.Client.Movement
{
    /// <summary>
    /// Datos de diseño del movimiento a pie (asset editable). Se traducen a <see cref="MovementTuning"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Litoral/Movimiento a pie", fileName = "MovimientoAPie")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Velocidades (m/s)")]
        public float WalkSpeed;
        public float RunSpeed;
        public float CrouchSpeed;

        [Header("Control")]
        [Tooltip("m/s²")] public float GroundAcceleration;
        [Range(0f, 1f)] public float AirControl;

        [Header("Salto y gravedad")]
        [Tooltip("m/s hacia arriba al saltar")] public float JumpSpeed;
        [Tooltip("m/s²")] public float Gravity;
        [Tooltip("m/s hacia abajo mientras está en el piso")] public float GroundStickSpeed;

        [Header("Alturas (m)")]
        public float StandingHeight;
        public float CrouchingHeight;

        public MovementTuning ToTuning() => new MovementTuning
        {
            WalkSpeed = WalkSpeed,
            RunSpeed = RunSpeed,
            CrouchSpeed = CrouchSpeed,
            GroundAcceleration = GroundAcceleration,
            AirControl = AirControl,
            JumpSpeed = JumpSpeed,
            Gravity = Gravity,
            GroundStickSpeed = GroundStickSpeed,
            StandingHeight = StandingHeight,
            CrouchingHeight = CrouchingHeight,
        };
    }
}
