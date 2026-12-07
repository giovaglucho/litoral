using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Banking
{
    /// <summary>
    /// El Banco Ribereño (GDD §4 y §10, H3.1):
    /// - La cuenta se abre en la ventanilla, solo como vecino, depositando un mínimo en efectivo
    ///   (trámite de mantener una tecla, quieto). Ese mínimo pasa a ser plata limpia.
    /// - El cajero da plata de la cuenta en efectivo: sale sucia (se pierde si te agarran).
    /// Ambas cosas siguen el patrón Iniciar → Completar / Cancelar.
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
            if (!input.HoldOpen && !input.HoldWithdraw) state.WaitRelease = false;
            bool still = player.HorizontalSpeed <= tuning.CancelSpeed;

            UpdateOpening(state, isNeighbor, input.HoldOpen && state.NearCounter, still, bag, tuning, deltaTime);
            UpdateWithdraw(state, input.HoldWithdraw && state.NearAtm, still, bag, tuning, deltaTime);
        }

        /// <summary>Por qué no se puede abrir la cuenta ahora (None = se puede).</summary>
        public static BankRefusal CanOpen(BankState state, bool isNeighbor, Backpack bag, BankTuning tuning)
        {
            if (!isNeighbor) return BankRefusal.NotNeighbor;
            if (state.Account.IsOpen) return BankRefusal.AlreadyOpen;
            if (bag.Cash < tuning.OpeningMinimum) return BankRefusal.NotEnoughCash;
            return BankRefusal.None;
        }

        /// <summary>Por qué el cajero no da plata ahora (None = puede).</summary>
        public static BankRefusal CanWithdraw(BankState state)
        {
            if (!state.Account.IsOpen) return BankRefusal.NoAccount;
            if (state.Account.Balance <= 0) return BankRefusal.NoBalance;
            return BankRefusal.None;
        }

        private static void UpdateOpening(BankState state, bool isNeighbor, bool holding, bool still, Backpack bag,
            BankTuning tuning, float deltaTime)
        {
            BankRefusal refusal = CanOpen(state, isNeighbor, bag, tuning);
            if (state.Opening == null)
            {
                if (!holding || state.WaitRelease) return;
                if (refusal != BankRefusal.None)
                {
                    Refuse(state, refusal);
                    return;
                }
                state.Opening = new HoldAction(tuning.OpenSeconds);
                state.Events.Add(BankEvent.OpenStarted);
            }

            switch (state.Opening.Tick(holding, still && refusal == BankRefusal.None, deltaTime))
            {
                case HoldResult.Cancelled:
                    state.Opening = null;
                    state.Events.Add(BankEvent.OpenCancelled);
                    break;
                case HoldResult.Completed:
                    state.Opening = null;
                    state.WaitRelease = true;
                    bag.TakeCash(tuning.OpeningMinimum);
                    state.Account.Open(tuning.OpeningMinimum);
                    state.Events.Add(BankEvent.AccountOpened);
                    break;
            }
        }

        private static void UpdateWithdraw(BankState state, bool holding, bool still, Backpack bag, BankTuning tuning,
            float deltaTime)
        {
            BankRefusal refusal = CanWithdraw(state);
            if (state.Withdrawing == null)
            {
                if (!holding || state.WaitRelease) return;
                if (refusal != BankRefusal.None)
                {
                    Refuse(state, refusal);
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
                    state.LastWithdrawn = state.Account.Withdraw(tuning.WithdrawAmount);
                    bag.AddCash(state.LastWithdrawn);
                    state.Events.Add(BankEvent.Withdrawn);
                    break;
            }
        }

        private static void Refuse(BankState state, BankRefusal refusal)
        {
            state.Refusal = refusal;
            state.WaitRelease = true;
            state.Events.Add(BankEvent.Refused);
        }
    }
}
