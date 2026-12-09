namespace Litoral.Simulation.Missions
{
    /// <summary>
    /// Lo que pasa en el mundo en este tick, desde el punto de vista de la misión. El cliente lo llena con lo que ve
    /// (estados y cosas que acaban de pasar); la misión recuerda lo que ya se hizo aunque todavía no le tocara.
    /// </summary>
    public struct MissionFacts
    {
        public bool TalkedToOwner;
        public bool ReachedCity;
        public bool Masked;
        public bool LootInBag;
        public bool Sold;
        public bool CashCollected;
        public bool AtRefuge;

        public bool Met(MissionGoal goal)
        {
            switch (goal)
            {
                case MissionGoal.TalkToOwner: return TalkedToOwner;
                case MissionGoal.GoToCity: return ReachedCity;
                case MissionGoal.PutOnMask: return Masked;
                case MissionGoal.TakeLoot: return LootInBag;
                case MissionGoal.SellToFence: return Sold;
                case MissionGoal.CollectCash: return CashCollected;
                case MissionGoal.ReturnToRefuge: return AtRefuge;
                default: return false;
            }
        }
    }
}
