using System;
using Litoral.Simulation.Banking;
using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Lo que se hace con Cacho en el Parador (H3.2): lavar efectivo al instante (se queda una comisión y el resto va a
    /// la cuenta del Banco Ribereño) y guardar o sacar plata del escondite.
    /// </summary>
    public static class ParadorSystem
    {
        /// <summary>Lo que se queda Cacho por lavar <paramref name="amount"/> (redondeado al peso).</summary>
        public static int Commission(int amount, ParadorTuning tuning) =>
            amount <= 0 ? 0 : (int)MathF.Round(amount * tuning.LaunderCommission);

        public static ParadorRefusal CanLaunder(BankState bank, Backpack bag, int amount)
        {
            if (!bank.Account.IsOpen) return ParadorRefusal.NoAccount;
            if (bag.Cash <= 0) return ParadorRefusal.NoCash;
            if (amount <= 0 || amount > bag.Cash) return ParadorRefusal.InvalidAmount;
            return ParadorRefusal.None;
        }

        /// <summary>Lava <paramref name="amount"/> del efectivo encima. Devuelve cuánto llegó a la cuenta (0 si no se pudo).</summary>
        public static int Launder(BankState bank, Backpack bag, int amount, ParadorTuning tuning, out ParadorRefusal refusal)
        {
            if (bank == null) throw new ArgumentNullException(nameof(bank));
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            refusal = CanLaunder(bank, bag, amount);
            if (refusal != ParadorRefusal.None) return 0;
            int net = amount - Commission(amount, tuning);
            bag.TakeCash(amount);
            BankSystem.Launder(bank, net);
            return net;
        }

        /// <summary>Guarda efectivo en el escondite (lo que entre). Devuelve cuánto guardó.</summary>
        public static int Deposit(CashStash stash, Backpack bag, int amount, out ParadorRefusal refusal)
        {
            refusal = ParadorRefusal.None;
            if (bag.Cash <= 0) refusal = ParadorRefusal.NoCash;
            else if (stash.Room <= 0) refusal = ParadorRefusal.StashFull;
            else if (amount <= 0) refusal = ParadorRefusal.InvalidAmount;
            if (refusal != ParadorRefusal.None) return 0;
            int moved = stash.Put(amount < bag.Cash ? amount : bag.Cash);
            bag.TakeCash(moved);
            return moved;
        }

        /// <summary>Saca efectivo del escondite (lo que haya). Devuelve cuánto sacó.</summary>
        public static int Withdraw(CashStash stash, Backpack bag, int amount, out ParadorRefusal refusal)
        {
            refusal = ParadorRefusal.None;
            if (stash.Amount <= 0) refusal = ParadorRefusal.StashEmpty;
            else if (amount <= 0) refusal = ParadorRefusal.InvalidAmount;
            if (refusal != ParadorRefusal.None) return 0;
            int moved = stash.Take(amount);
            bag.AddCash(moved);
            return moved;
        }
    }
}
