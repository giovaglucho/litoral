using Litoral.Client.Characters;
using Litoral.Client.Roles;
using Litoral.Simulation.Heists;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Pose del jugador mientras hace una acción larga (MB.3): en cuclillas para forzar la puerta o abrir la caja fuerte,
    /// arrodillado en el panel, un golpe para romper la vitrina o el panel, y manos adelante para la caja, los muebles
    /// y el pasamontañas.
    /// </summary>
    public sealed class PlayerActionPose : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PlayerRoleController roles;
        [Tooltip("Segundos mínimos que se ve el golpe aunque la acción dure menos.")]
        [SerializeField] private float strikeHoldSeconds = 0.45f;

        private ActionPose pose;

        private void Start() => pose = new ActionPose(player.GetComponentInChildren<Animator>(), strikeHoldSeconds);

        private void Update() => pose?.Set(Wanted());

        private ActionPoseKind Wanted()
        {
            if (roles != null && roles.Role != null && roles.Role.MaskInProgress) return ActionPoseKind.Handle;
            HeistState state = heist != null ? heist.State : null;
            if (state == null || state.Active == null) return ActionPoseKind.None;
            return For(state.ActiveAction);
        }

        public static ActionPoseKind For(HeistAction action)
        {
            switch (action)
            {
                case HeistAction.ForceDoor:
                case HeistAction.PickDoor:
                case HeistAction.OpenSafeWithKey:
                case HeistAction.DrillSafe:
                    return ActionPoseKind.Squat;
                case HeistAction.TamperPanel:
                    return ActionPoseKind.Kneel;
                case HeistAction.SmashCase:
                case HeistAction.SmashPanel:
                    return ActionPoseKind.Strike;
                case HeistAction.BreakRegister:
                case HeistAction.PickRegister:
                case HeistAction.SearchCabinet:
                case HeistAction.OpenDoor:
                    return ActionPoseKind.Handle;
                default:
                    return ActionPoseKind.None;
            }
        }
    }
}
