using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Pantalla del golpe chico (GDD §17): menú chico junto al objeto con 1 a 3 acciones y su barra,
    /// estado del golpe (alarma, policía, llave) arriba a la derecha y lo que llevás encima abajo a la derecha.
    /// </summary>
    public sealed class HeistHud : MonoBehaviour
    {
        private const float NearShopDistance = 30f;

        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PlayerCharacter player;

        private GUIStyle panel;
        private GUIStyle text;
        private GUIStyle small;
        private GUIStyle title;
        private GUIStyle key;
        private GUIStyle blocked;
        private Texture2D barBack;
        private Texture2D barFill;
        private Texture2D keyBack;
        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || heist.State == null || ModalUi.Open) return;
            EnsureStyles();
            if (view == null) view = Camera.main;
            HeistState state = heist.State;
            DrawMenu(state);
            DrawStatus(state);
            DrawBag();
        }

        private void DrawMenu(HeistState state)
        {
            HeistMenu menu = state.Menu;
            if (menu.IsEmpty || view == null) return;
            Vector3 screen = view.WorldToScreenPoint(heist.MenuAnchor(menu));
            if (screen.z <= 0f) return;
            const float width = 380f;
            float height = 44f + menu.Options.Count * 30f + (state.Active != null ? 22f : 0f);
            // Al lado del objeto; sin tapar la columna de la izquierda (rol y controles) ni la fama (abajo al centro).
            float x = Mathf.Clamp(screen.x + 50f, 500f, Screen.width - width - 10f);
            float y = Mathf.Clamp(Screen.height - screen.y - height / 2f, 190f, Screen.height - height - 120f);
            GUI.Box(new Rect(x, y, width, height), GUIContent.none, panel);
            GUI.Label(new Rect(x + 12, y + 6, width - 24, 26), SpotName(menu.Kind), title);
            float row = y + 38f;
            for (int i = 0; i < menu.Options.Count; i++)
            {
                HeistOption option = menu.Options[i];
                GUI.DrawTexture(new Rect(x + 12, row + 2, 24, 22), keyBack);
                GUI.Label(new Rect(x + 12, row + 2, 24, 22), ShopHeistController.OptionKeys[i].ToString(), key);
                string label = ActionName(option.Action);
                if (option.Enabled)
                {
                    string detail = ActionDetail(option.Action);
                    GUI.Label(new Rect(x + 44, row, width - 56, 26), detail.Length > 0 ? $"{label}  ·  {detail}" : label, text);
                }
                else
                {
                    GUI.Label(new Rect(x + 44, row, width - 56, 26), $"{label}  ·  {Reason(option.Blocked)}", blocked);
                }
                if (state.Active != null && state.ActiveAction == option.Action)
                {
                    var bar = new Rect(x + 44, row + 28, width - 60, 10);
                    GUI.DrawTexture(bar, barBack);
                    GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * state.Active.Progress, bar.height), barFill);
                    row += 22f;
                }
                row += 30f;
            }
        }

        private void DrawStatus(HeistState state)
        {
            bool near = (player.State.Position - heist.Layout.FrontDoorOutside).HorizontalLength < NearShopDistance;
            bool busy = state.Started || state.Alarm != AlarmState.Armed || state.Police != PoliceState.None
                || state.Outcome != HeistOutcome.InProgress;
            if (!near && !busy) return;

            var area = new Rect(Screen.width - 376, 48, 360, 128);
            GUILayout.BeginArea(area, panel);
            if (state.Outcome != HeistOutcome.InProgress)
            {
                GUILayout.Label(heist.ShopName.ToUpperInvariant() + " · CERRADO", title);
                GUILayout.Label(state.Outcome == HeistOutcome.Escaped ? "Te escapaste." : "Te arrestaron.", text);
                GUILayout.Label($"Vuelve a abrir en {Mathf.CeilToInt(Mathf.Max(0f, state.ReopenTimer))} s (lejos del local).", text);
                GUILayout.EndArea();
                return;
            }
            GUILayout.Label(heist.ShopName.ToUpperInvariant() + (state.Started ? " · GOLPE EN CURSO" : ""), title);
            GUILayout.Label("Alarma: " + AlarmText(state), text);
            GUILayout.Label("Policía: " + PoliceText(state), text);
            GUILayout.Label(state.HasKey ? "Llave de la caja fuerte: la tenés vos" : "Llave de la caja fuerte: la tiene el encargado", small);
            GUILayout.EndArea();
        }

        /// <summary>Lo que llevás encima: efectivo y mochila (con cuánto lugar queda).</summary>
        private void DrawBag()
        {
            Backpack bag = heist.Bag;
            GridInventory grid = bag.Grid;
            bool hasItems = !grid.IsEmpty;
            float height = 52f + 25f + (hasItems ? 25f : 0f);
            var area = new Rect(Screen.width - 376, Screen.height - height - 16, 360, height);
            GUILayout.BeginArea(area, panel);
            GUILayout.Label("ENCIMA · " + ShopHeistController.Money(bag.TotalValue), title);
            GUILayout.Label($"Efectivo {ShopHeistController.Money(bag.Cash)}  ·  mochila {grid.UsedCells}/{grid.Width * grid.Height}", small);
            if (hasItems) GUILayout.Label($"{grid.Count} objetos ({ShopHeistController.Money(grid.TotalValue)}) · Tab para verlos", small);
            GUILayout.EndArea();
        }

        private static string AlarmText(HeistState state)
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

        private static string PoliceText(HeistState state)
        {
            switch (state.Police)
            {
                case PoliceState.Dispatched: return state.PoliceEta < 1f ? "está llegando" : $"llega en {Mathf.CeilToInt(state.PoliceEta)} s";
                case PoliceState.OnScene: return "¡en el lugar!";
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

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            panel.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.78f));
            barBack = Solid(new Color(1f, 1f, 1f, 0.15f));
            barFill = Solid(new Color(1f, 0.62f, 0.25f, 1f));
            keyBack = Solid(new Color(1f, 0.62f, 0.25f, 0.95f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            small = new GUIStyle(text) { fontSize = 14 };
            small.normal.textColor = new Color(0.78f, 0.8f, 0.84f);
            blocked = new GUIStyle(text);
            blocked.normal.textColor = new Color(0.6f, 0.62f, 0.66f);
            title = new GUIStyle(text) { fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            key = new GUIStyle(text) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            key.normal.textColor = new Color(0.08f, 0.06f, 0.05f);
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
