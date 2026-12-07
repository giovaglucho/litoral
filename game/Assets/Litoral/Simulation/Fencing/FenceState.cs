using System.Collections.Generic;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Fencing
{
    /// <summary>Estado del reducidor: dónde está la camioneta, lo ofrecido y la plata que dejó sobre la mesa.</summary>
    public sealed class FenceState
    {
        public FenceState(FenceTuning tuning, int spot = 0)
        {
            Spot = spot;
            RelocateTimer = tuning.RelocateSeconds;
            Offer = new GridInventory(tuning.OfferWidth, tuning.OfferHeight);
        }

        /// <summary>Lugar actual de la camioneta (índice en la lista de lugares).</summary>
        public int Spot;
        public float RelocateTimer;
        /// <summary>El jugador está frente a la mesa.</summary>
        public bool Near;
        /// <summary>La ventana de venta está abierta.</summary>
        public bool Trading;
        /// <summary>Lo que el jugador le está ofreciendo (todavía es suyo hasta vender).</summary>
        public readonly GridInventory Offer;
        /// <summary>Plata que pagó y está sobre la mesa: hay que juntarla.</summary>
        public int TableCash;
        public HoldAction Collect;
        public bool WaitRelease;
        /// <summary>Lo último que pagó (para el aviso).</summary>
        public int LastSale;
        /// <summary>Lo último que se juntó de la mesa.</summary>
        public int LastCollected;
        /// <summary>Multiplica lo que paga (la fama del jugador; 1 = sin cambio).</summary>
        public float PriceFactor = 1f;

        public readonly List<FenceEvent> Events = new List<FenceEvent>();
    }
}
