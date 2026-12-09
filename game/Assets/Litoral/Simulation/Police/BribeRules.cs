namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte D: la coima (GDD §4, B11). El esposado ofrece plata de su cuenta del banco, de a un escalón y hasta un
    /// máximo; mientras el policía contesta, la entrega se frena. Si acepta, el ladrón queda libre con todo y el policía
    /// suma la coima a lo del turno; si rechaza o no contesta, la entrega sigue y se puede ofrecer de nuevo, más.
    /// </summary>
    public static class BribeRules
    {
        /// <summary>Si la oferta vale.</summary>
        /// <param name="previous">La oferta anterior de este arresto (0 si no hubo).</param>
        public static BribeRefusal Check(PoliceTuning tuning, bool detained, bool pending, int offersMade, int previous,
            int amount, int balance)
        {
            if (!detained) return BribeRefusal.NotDetained;
            if (pending) return BribeRefusal.Pending;
            if (offersMade >= tuning.BribeOffers) return BribeRefusal.NoOffersLeft;
            if (tuning.BribeStep <= 0 || amount < tuning.BribeStep || amount > tuning.BribeMax || amount % tuning.BribeStep != 0)
                return BribeRefusal.BadAmount;
            if (amount <= previous) return BribeRefusal.NotHigher;
            if (amount > balance) return BribeRefusal.NoFunds;
            return BribeRefusal.None;
        }

        /// <summary>La oferta más alta que se puede hacer con este saldo (0 si no alcanza ni para un escalón).</summary>
        public static int MaxOffer(PoliceTuning tuning, int balance)
        {
            if (tuning.BribeStep <= 0) return 0;
            int top = balance < tuning.BribeMax ? balance : tuning.BribeMax;
            return top / tuning.BribeStep * tuning.BribeStep;
        }

        /// <summary>La oferta mínima que todavía vale (un escalón más que la anterior).</summary>
        public static int MinOffer(PoliceTuning tuning, int previous) => previous + tuning.BribeStep;
    }
}
