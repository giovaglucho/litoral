namespace Litoral.Simulation.Fencing
{
    /// <summary>Números del reducidor (vienen de un asset de datos, no del código).</summary>
    public sealed class FenceTuning
    {
        /// <summary>Distancia a la mesa para negociar o juntar la plata (m).</summary>
        public float InteractDistance;
        /// <summary>Moverse más rápido que esto cancela juntar la plata (m/s).</summary>
        public float CancelSpeed;
        /// <summary>Segundos para juntar la plata de la mesa (exposición).</summary>
        public float CollectSeconds;
        /// <summary>Cada cuánto la camioneta cambia de lugar (s).</summary>
        public float RelocateSeconds;
        /// <summary>Solo se muda si el jugador está más lejos que esto (m): no desaparece en la cara.</summary>
        public float RelocateMinDistance;
        /// <summary>Qué parte del valor paga (0 a 1). Más adelante depende de la fama.</summary>
        public float PriceRate;
        /// <summary>Tamaño de la grilla de lo que se le ofrece.</summary>
        public int OfferWidth;
        public int OfferHeight;
        /// <summary>$ que paga por cada ficha de la ruleta, sea del valor que sea (en el género, una trampa: se cambian en la timba).</summary>
        public int ChipPrice;
    }
}
