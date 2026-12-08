using Litoral.Client.Inventory;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Robbery;
using Litoral.Client.Interface;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Menú chico del golpe junto al objeto (GDD §17): 1 a 3 acciones con su tecla y la barra de la que está en curso.
    /// El estado del golpe y lo que llevás encima los dibuja <see cref="GameHud"/> (H2.8).
    /// </summary>
    public sealed class HeistHud : MonoBehaviour
    {
        [SerializeField] private ShopHeistController heist;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || heist.State == null || ModalUi.Open) return;
            if (view == null) view = Camera.main;
            HeistState state = heist.State;
            HeistMenu menu = state.Menu;
            if (menu.IsEmpty || view == null) return;
            Vector3 screen = view.WorldToScreenPoint(heist.MenuAnchor(menu));
            if (screen.z <= 0f) return;
            HudKit.Begin();
            int blocked = 0;
            foreach (HeistOption option in menu.Options) if (!option.Enabled) blocked++;
            Rect rect = ObjectMenu.Open(screen, SpotName(menu.Kind), menu.Options.Count, blocked);
            float row = ObjectMenu.FirstRow(rect);
            for (int i = 0; i < menu.Options.Count; i++)
            {
                HeistOption option = menu.Options[i];
                float progress = state.Active != null && state.ActiveAction == option.Action ? state.Active.Progress : -1f;
                row = ObjectMenu.Row(rect, row, ShopHeistController.OptionKeys[i].ToString(), i == 0, ActionName(option.Action),
                    option.Enabled ? ActionDetail(option.Action) : Reason(option.Blocked), option.Enabled, progress);
            }
        }

        public static string AlarmText(HeistState state)
        {
            switch (state.Alarm)
            {
                case AlarmState.Countdown: return $"¡suena en {Mathf.CeilToInt(state.AlarmCountdown)} s!";
                case AlarmState.Ringing: return "SONANDO";
                case AlarmState.Disabled: return state.NeighborCallPending
                    ? $"anulada (un vecino avisa en {Mathf.CeilToInt(state.NeighborCallTimer)} s)"
                    : "anulada";
                default: return "activa";
            }
        }

        public static string PoliceText(HeistState state)
        {
            switch (state.Police)
            {
                case PoliceState.Dispatched: return state.PoliceEta < 1f ? "denunciado · está llegando" : $"denunciado · llega en {Clock(state.PoliceEta)}";
                case PoliceState.OnScene: return "está en el local";
                default: return "nadie avisó";
            }
        }

        public static string SpotName(HeistSpotKind kind)
        {
            switch (kind)
            {
                case HeistSpotKind.AlarmPanel: return "Panel de alarma";
                case HeistSpotKind.ServiceDoorOutside:
                case HeistSpotKind.ServiceDoorInside: return "Puerta de servicio";
                case HeistSpotKind.Register: return "Caja registradora";
                case HeistSpotKind.DisplayCase: return "Vitrina";
                case HeistSpotKind.Cabinet: return "Gabinete";
                case HeistSpotKind.Safe: return "Caja fuerte";
                case HeistSpotKind.Employee: return "Encargado";
                default: return "";
            }
        }

        public static string ActionName(HeistAction action)
        {
            switch (action)
            {
                case HeistAction.TamperPanel: return "Manipular";
                case HeistAction.SmashPanel: return "Romper";
                case HeistAction.ForceDoor: return "Forzar";
                case HeistAction.PickDoor: return "Ganzúa";
                case HeistAction.OpenDoor: return "Abrir";
                case HeistAction.OpenRegister: return "Abrir la caja";
                case HeistAction.SmashCase: return "Romper el vidrio";
                case HeistAction.PickCase: return "Forzar la cerradura";
                case HeistAction.SearchCabinet: return "Revisar";
                case HeistAction.OpenSafeWithKey: return "Abrir con la llave";
                case HeistAction.DrillSafe: return "Taladrar";
                case HeistAction.AskForKey: return "Pedir la llave";
                case HeistAction.Browse: return "Revisar lo que quedó";
                default: return action.ToString();
            }
        }

        private static string ActionDetail(HeistAction action)
        {
            switch (action)
            {
                case HeistAction.TamperPanel:
                case HeistAction.PickDoor:
                case HeistAction.PickCase: return "lento, sin ruido";
                case HeistAction.SmashPanel: return "rápido, un vecino avisa";
                case HeistAction.ForceDoor:
                case HeistAction.SmashCase: return "rápido, salta la alarma";
                default: return "";
            }
        }

        private static string Reason(BlockReason reason)
        {
            switch (reason)
            {
                case BlockReason.NotRobber: return "solo como ladrón (mantené P)";
                case BlockReason.NeedsKey: return "falta la llave (la tiene el encargado)";
                case BlockReason.NeedsTool: return "falta un taladro";
                case BlockReason.NotControlled: return "primero apuntale (clic derecho)";
                default: return "";
            }
        }

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
