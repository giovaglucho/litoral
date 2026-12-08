namespace Litoral.Simulation.Parador
{
    /// <summary>El escondite de Cacho: guarda solo plata, hasta un tope. Lo que hay adentro no se pierde al caer preso.</summary>
    public sealed class CashStash
    {
        public CashStash(int capacity)
        {
            Capacity = capacity > 0 ? capacity : 0;
        }

        public int Capacity { get; }
        public int Amount { get; private set; }
        public int Room => Capacity - Amount;

        /// <summary>Guarda hasta <paramref name="amount"/> (lo que entre) y devuelve cuánto guardó.</summary>
        public int Put(int amount)
        {
            if (amount <= 0) return 0;
            int stored = amount < Room ? amount : Room;
            Amount += stored;
            return stored;
        }

        /// <summary>Saca hasta <paramref name="amount"/> (lo que haya) y devuelve cuánto sacó.</summary>
        public int Take(int amount)
        {
            if (amount <= 0) return 0;
            int taken = amount < Amount ? amount : Amount;
            Amount -= taken;
            return taken;
        }
    }
}
