using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Banking
{
    /// <summary>
    /// El Banco Ribereño (GDD §4 y §10):
    /// - La cuenta se abre en la ventanilla, solo como vecino, pagando un costo en efectivo que se gasta:
    ///   se toca la tecla, el empleado pregunta si estás seguro y se toca de nuevo para confirmar.
    ///   La cuenta abre en cero; en el banco no se deposita efectivo: se carga solo lavando.
    /// - El cajero da plata de la cuenta en efectivo: sale sucia (se pierde si te agarran).
    /// La extracción sigue el patrón Iniciar → Completar / Cancelar.
    /// </summary>
    public static class BankSystem
    {
        public static void Tick(BankState state, CharacterState player, bool isNeighbor, in BankInput input, Backpack bag,
            BankTuning tuning, Vec3 counter, Vec3 atm, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            state.Events.Clear();

            state.NearCounter = (player.Position - counter).HorizontalLength <= tuning.InteractDistance;
            state.NearAtm = (player.Position - atm).HorizontalLength <= tuning.InteractDistance;
            if (!input.HoldWithdraw) state.WaitRelease = false;
            bool still = player.HorizontalSpeed <= tuning.CancelSpeed;

            UpdateCounter(state, isNeighbor, input.PressCounter && state.NearCounter, bag, tuning, deltaTime);
            UpdateWithdraw(state, input.HoldWithdraw && state.NearAtm, still, bag, tuning, deltaTime);
        }

        /// <summary>Por qué no se puede abrir la cuenta ahora (None = se puede).</summary>
        public static BankRefusal CanOpen(BankState state, bool isNeighbor, Backpack bag, BankTuning tuning)
        {
            if (!isNeighbor) return BankRefusal.NotNeighbor;
            if (state.Account.IsOpen) return BankRefusal.AlreadyOpen;
            if (bag.Cash < tuning.OpeningCost) return BankRefusal.NotEnoughCash;
            return BankRefusal.None;
        }

        /// <summary>Por qué el cajero no da plata ahora (None = puede).</summary>
        public static BankRefusal CanWithdraw(BankState state, Backpack bag = null)
        {
            if (!state.Account.IsOpen) return BankRefusal.NoAccount;
            if (state.Account.Balance <= 0) return BankRefusal.NoBalance;
            if (bag != null && bag.CashRoom <= 0) return BankRefusal.NoRoom;
            return BankRefusal.None;
        }

        /// <summary>Plata lavada que entra a la cuenta (escritorio de lavado o dueño del Parador). Sin cuenta no entra.</summary>
        public static bool Launder(BankState state, int amount)
        {
            if (!state.Account.IsOpen || amount <= 0) return false;
            state.Account.AddLaundered(amount);
            return true;
        }

        private static void UpdateCounter(BankState state, bool isNeighbor, bool pressed, Backpack bag, BankTuning tuning,
            float deltaTime)
        {
            BankRefusal refusal = CanOpen(state, isNeighbor, bag, tuning);
            if (state.AwaitingConfirm)
            {
                state.ConfirmLeft -= deltaTime;
                if (!state.NearCounter || state.ConfirmLeft <= 0f || (refusal != BankRefusal.None && !pressed))
                {
                    state.AwaitingConfirm = false;
                    state.Events.Add(BankEvent.ConfirmCancelled);
                    return;
                }
                if (!pressed) return;
                state.AwaitingConfirm = false;
                if (refusal != BankRefusal.None)
                {
                    Refuse(state, refusal);
                    return;
                }
                bag.TakeCash(tuning.OpeningCost);
                state.Account.Open();
                state.Events.Add(BankEvent.AccountOpened);
                return;
            }

            if (!pressed) return;
            if (refusal != BankRefusal.None)
            {
                Refuse(state, refusal);
                return;
            }
            state.AwaitingConfirm = true;
            state.ConfirmLeft = tuning.ConfirmSeconds;
            state.Events.Add(BankEvent.ConfirmAsked);
        }

        private static void UpdateWithdraw(BankState state, bool holding, bool still, Backpack bag, BankTuning tuning,
            float deltaTime)
        {
            BankRefusal refusal = CanWithdraw(state, bag);
            if (state.Withdrawing == null)
            {
                if (!holding || state.WaitRelease) return;
                if (refusal != BankRefusal.None)
                {
                    Refuse(state, refusal, fromAtm: true);
                    return;
                }
                state.Withdrawing = new HoldAction(tuning.WithdrawSeconds);
                state.Events.Add(BankEvent.WithdrawStarted);
            }

            switch (state.Withdrawing.Tick(holding, still && refusal == BankRefusal.None, deltaTime))
            {
                case HoldResult.Cancelled:
                    state.Withdrawing = null;
                    state.Events.Add(BankEvent.WithdrawCancelled);
                    break;
                case HoldResult.Completed:
                    state.Withdrawing = null;
                    state.WaitRelease = true;
                    // Saca solo lo que entra en la mochila (la plata es un objeto de la grilla).
                    int room = bag.CashRoom;
                    state.LastWithdrawn = state.Account.Withdraw(tuning.WithdrawAmount < room ? tuning.WithdrawAmount : room);
                    bag.AddCash(state.LastWithdrawn);
                    state.Events.Add(BankEvent.Withdrawn);
                    break;
            }
        }

        private static void Refuse(BankState state, BankRefusal refusal, bool fromAtm = false)
        {
            state.Refusal = refusal;
            if (fromAtm) state.WaitRelease = true;
            state.Events.Add(BankEvent.Refused);
        }
    }
}
