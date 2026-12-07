using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Robo
{
    /// <summary>Datos de diseño del golpe chico (asset editable en Assets/Litoral/Data/Robo).</summary>
    [CreateAssetMenu(menuName = "Litoral/Golpe chico", fileName = "GolpeKiosco")]
    public sealed class RobberySettings : ScriptableObject
    {
        [Header("Acciones")]
        [Tooltip("m")] public float InteractDistance;
        [Tooltip("m/s: más rápido que esto cancela la acción")] public float CancelSpeed;
        [Tooltip("s")] public float PanelTamperSeconds;
        [Tooltip("s")] public float RegisterOpenSeconds;
        [Tooltip("$ en la caja")] public int RegisterCash;

        [Header("Alarma y empleado")]
        [Tooltip("s desde que se entra hasta que suena")] public float AlarmCountdownSeconds;
        [Tooltip("s para apuntarle antes de que avise")] public float EmployeeReactionSeconds;
        [Tooltip("m")] public float AimControlDistance;
        [Tooltip("grados a cada lado")] public float AimControlConeDegrees;

        [Header("Policía")]
        [Tooltip("s desde el aviso hasta que llega")] public float PoliceResponseSeconds;
        [Tooltip("m/s corriendo")] public float OfficerSprintSpeed;
        [Tooltip("m")] public float ArrestDistance;
        [Tooltip("s de contacto para esposar")] public float ArrestSeconds;
        [Tooltip("m desde la puerta para escaparse con el botín")] public float EscapeDistance;
        [Tooltip("m de ventaja sobre el policía para escaparse")] public float LoseDistance;

        public RobberyTuning ToTuning() => new RobberyTuning
        {
            InteractDistance = InteractDistance,
            CancelSpeed = CancelSpeed,
            PanelTamperSeconds = PanelTamperSeconds,
            AlarmCountdownSeconds = AlarmCountdownSeconds,
            EmployeeReactionSeconds = EmployeeReactionSeconds,
            AimControlDistance = AimControlDistance,
            AimControlConeDegrees = AimControlConeDegrees,
            RegisterOpenSeconds = RegisterOpenSeconds,
            RegisterCash = RegisterCash,
            PoliceResponseSeconds = PoliceResponseSeconds,
            ArrestDistance = ArrestDistance,
            ArrestSeconds = ArrestSeconds,
            EscapeDistance = EscapeDistance,
            LoseDistance = LoseDistance,
        };
    }
}