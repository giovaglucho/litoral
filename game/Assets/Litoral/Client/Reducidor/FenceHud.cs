using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Fencing;
using UnityEngine;

namespace Litoral.Client.Fencing
{
    /// <summary>
    /// Lo del reducidor sobre la escena: el cartel sobre el furgón con la distancia y el menú junto a la mesa
    /// (vender, juntar la plata con su barra). Dónde atiende lo muestra <see cref="GameHud"/> (H2.8).
    /// </summary>
    public sealed class FenceHud : MonoBehaviour
    {
        private const float LabelDistance = 160f;

        [SerializeField] private FenceController fence;
        [SerializeField] private PlayerCharacter player;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || fence.State == null || ModalUi.Open) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            HudKit.Begin();
            float distance = Vector3.Distance(player.transform.position, fence.CounterPosition);
            DrawVanLabel(distance);
            if (fence.State.Near) DrawMenu();
        }

        private void DrawVanLabel(float distance)
        {
            if (distance > LabelDistance || fence.State.Near) return;
            Vector3 screen = view.WorldToScreenPoint(fence.VanPosition + Vector3.up * 2.9f);
            if (screen.z <= 0f) return;
            float s = HudKit.Scale;
            var rect = new Rect(screen.x / s - 70f, (Screen.height - screen.y) / s - 22f, 140f, 44f);
            HudKit.Panel(rect, HudKit.Ink, 8);
            HudKit.Panel(new Rect(rect.x, rect.y, rect.width, 4f), HudKit.Blue, 2);
            HudKit.Label(new Rect(rect.x, rect.y + 6f, rect.width, 18f), "REDUCIDOR", HudKit.Text(13, true, true, TextAnchor.UpperCenter), HudKit.Sky);
            HudKit.Label(new Rect(rect.x, rect.y + 23f, rect.width, 18f), $"{distance:0} m", HudKit.Text(14, true, false, TextAnchor.UpperCenter), HudKit.Cream);
        }

        private void DrawMenu()
        {
            FenceState state = fence.State;
            Vector3 screen = view.WorldToScreenPoint(fence.CounterPosition + Vector3.up * 1.2f);
            if (screen.z <= 0f) return;
            bool collecting = state.Collect != null && state.Collect.Active;
            Rect rect = ObjectMenu.Open(screen, "Reducidor", 2, collecting);
            float row = ObjectMenu.FirstRow(rect);
            row = ObjectMenu.Row(rect, row, FenceController.TradeKey.ToString(), true, "Vender botín",
                fence.CanSell ? "abre la mochila" : "solo como ladrón (mantené P)", fence.CanSell);
            bool cash = state.TableCash > 0;
            ObjectMenu.Row(rect, row, FenceController.CollectKey.ToString(), false,
                cash ? $"Juntar la plata ({FenceController.Money(state.TableCash)})" : "Juntar la plata",
                cash ? "mantener, quieto" : "no hay nada sobre la mesa", cash, collecting ? state.Collect.Progress : -1f);
        }
    }
}
