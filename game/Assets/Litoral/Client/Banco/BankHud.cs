using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Banking;
using UnityEngine;

namespace Litoral.Client.Banking
{
    /// <summary>
    /// Lo del banco sobre la escena: el menú junto a la ventanilla (abrir la cuenta) y junto al cajero (extraer),
    /// con la barra de la acción. El saldo de la cuenta lo muestra <see cref="GameHud"/>.
    /// </summary>
    public sealed class BankHud : MonoBehaviour
    {
        [SerializeField] private BankController bank;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || bank.State == null || ModalUi.Open) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            HudKit.Begin();
            if (bank.State.NearCounter) DrawCounter();
            else if (bank.State.NearAtm) DrawAtm();
        }

        private void DrawCounter()
        {
            BankState state = bank.State;
            Vector3 screen = view.WorldToScreenPoint(bank.CounterPosition + Vector3.up * 1.3f);
            if (screen.z <= 0f) return;
            string key = BankController.UseKey.ToString();
            BankRefusal why = state.AwaitingConfirm ? BankRefusal.None : BankSystem.CanOpen(state, bank.IsNeighbor, bank.Bag, bank.Tuning);
            Rect rect = ObjectMenu.Open(screen, "Ventanilla · Banco Ribereño", 1, why == BankRefusal.None ? 0 : 1);
            if (state.AwaitingConfirm)
            {
                // El empleado preguntó si estás seguro: la barra muestra el tiempo que queda para confirmar.
                ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), key, true, "¿Seguro? Confirmar",
                    $"pagás {BankController.Money(bank.Tuning.OpeningCost)}, no se devuelve", true,
                    Mathf.Clamp01(state.ConfirmLeft / Mathf.Max(bank.Tuning.ConfirmSeconds, 0.01f)));
                return;
            }
            string detail = why == BankRefusal.None
                ? $"cuesta {BankController.Money(bank.Tuning.OpeningCost)} en efectivo"
                : Short(why);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), key, false, "Abrir la cuenta", detail, why == BankRefusal.None);
        }

        private void DrawAtm()
        {
            BankState state = bank.State;
            Vector3 screen = view.WorldToScreenPoint(bank.AtmPosition + Vector3.up * 1.3f);
            if (screen.z <= 0f) return;
            bool busy = state.Withdrawing != null && state.Withdrawing.Active;
            BankRefusal why = BankSystem.CanWithdraw(state);
            Rect rect = ObjectMenu.Open(screen, "Cajero automático", 1, why == BankRefusal.None ? 0 : 1);
            string detail = why == BankRefusal.None
                ? $"mantener · en la cuenta: {BankController.Money(state.Account.Balance)}"
                : Short(why);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), BankController.UseKey.ToString(), false,
                $"Extraer {BankController.Money(bank.Tuning.WithdrawAmount)}", detail, why == BankRefusal.None,
                busy ? state.Withdrawing.Progress : -1f);
        }

        private string Short(BankRefusal why)
        {
            switch (why)
            {
                case BankRefusal.NotNeighbor: return "solo como vecino";
                case BankRefusal.NotEnoughCash: return $"cuesta {BankController.Money(bank.Tuning.OpeningCost)} en efectivo";
                case BankRefusal.AlreadyOpen: return "ya tenés cuenta";
                case BankRefusal.NoAccount: return "sin cuenta (se abre en la ventanilla)";
                case BankRefusal.NoBalance: return "en $ 0: se carga lavando";
                default: return "";
            }
        }
    }
}
