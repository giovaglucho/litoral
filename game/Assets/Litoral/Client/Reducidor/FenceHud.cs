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
        private const float LabelDistance = 45f;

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
            // Solo identifica el furgón de cerca: la distancia está en el rumbo y el lugar en el minimapa (§9.1).
            Vector3 screen = view.WorldToScreenPoint(fence.VanPosition + Vector3.up * 2.9f);
            if (screen.z <= 0f) return;
            float s = HudKit.Scale;
            var rect = new Rect(screen.x / s - 62f, (Screen.height - screen.y) / s - 16f, 124f, 32f);
            HudKit.Panel(rect, HudKit.Card, 8);
            HudKit.Label(rect, "REDUCIDOR", HudKit.Text(16, true, true, TextAnchor.MiddleCenter), HudKit.Sky);
        }

        private void DrawMenu()
        {
            FenceState state = fence.State;
            Vector3 screen = view.WorldToScreenPoint(fence.CounterPosition + Vector3.up * 1.2f);
            if (screen.z <= 0f) return;
            bool collecting = state.Collect != null && state.Collect.Active;
            bool cash = state.TableCash > 0;
            Rect rect = ObjectMenu.Open(screen, "Reducidor", 2, (fence.CanSell ? 0 : 1) + (cash ? 0 : 1));
            float row = ObjectMenu.FirstRow(rect);
            row = ObjectMenu.Row(rect, row, fence.Selected == FenceController.TradeOption, "Vender botín",
                fence.CanSell ? "abre la mochila" : "solo como ladrón (mantené P)", fence.CanSell);
            ObjectMenu.Row(rect, row, fence.Selected == FenceController.CollectOption,
                cash ? $"Juntar la plata ({FenceController.Money(state.TableCash)})" : "Juntar la plata",
                !cash ? "no hay nada sobre la mesa" : fence.Bag.CashRoom <= 0 ? "no entra: hacé lugar" : "mantener, quieto",
                cash && fence.Bag.CashRoom > 0, collecting ? state.Collect.Progress : -1f);
        }
    }
}
