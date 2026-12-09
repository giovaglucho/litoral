using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// El escondite de Cacho en el Parador (H3.2): guardar o sacar plata. Lavar no se lava acá: solo en la base (H9).
    /// </summary>
    public static class ParadorSystem
    {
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

        /// <summary>Saca efectivo del escondite (lo que haya y entre en la mochila). Devuelve cuánto sacó.</summary>
        public static int Withdraw(CashStash stash, Backpack bag, int amount, out ParadorRefusal refusal)
        {
            refusal = ParadorRefusal.None;
            if (stash.Amount <= 0) refusal = ParadorRefusal.StashEmpty;
            else if (amount <= 0) refusal = ParadorRefusal.InvalidAmount;
            else if (bag.CashRoom <= 0) refusal = ParadorRefusal.NoRoom;
            if (refusal != ParadorRefusal.None) return 0;
            int room = bag.CashRoom;
            int moved = stash.Take(amount < room ? amount : room);
            bag.AddCash(moved);
            return moved;
        }
    }
}
