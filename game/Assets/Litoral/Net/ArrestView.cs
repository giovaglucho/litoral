using System.Collections.Generic;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Police;

namespace Litoral.Net
{
    /// <summary>F3 parte C: lo que una ventana sabe del arresto (lo manda el servidor en el mensaje <see cref="MessageType.Arrest"/>).</summary>
    public sealed class ArrestView
    {
        /// <summary>Lo que hace con otro (esposar, reducir, cortar): a quién y cuánto lleva (0 a 1).</summary>
        public ArrestKind Doing;
        public byte DoingTo;
        public float DoingProgress;

        /// <summary>Lo que otro le hace a este jugador (lo reducen, lo esposan, le cortan el arresto).</summary>
        public ArrestKind Suffering;
        public byte SufferingFrom;
        public float SufferingProgress;

        /// <summary>Cómo está según el servidor; esposado: cuánto falta para la entrega y quién lo esposó.</summary>
        public CustodyStatus Status;
        public float HandoverLeft;
        public byte DetainedBy;

        /// <summary>Le ordenaron rendirse: quién y cuánto le queda al bono.</summary>
        public byte OrderedBy;
        public float OrderLeft;

        /// <summary>Policía: segundos hasta poder volver a gritar "¡rendite!".</summary>
        public float OrderCooldown;

        /// <summary>F3 parte D: el saldo de la cuenta según el servidor.</summary>
        public int Balance;

        /// <summary>F3 parte D, esposado: la coima ofrecida que espera respuesta, cuánto le queda, ofertas que quedan y la anterior.</summary>
        public int BribeAmount;
        public float BribeLeft;
        public int BribeOffersLeft;
        public int BribeLast;

        /// <summary>F3 parte D, policía: le ofrecen coima: quién, cuánto y cuánto le queda para contestar.</summary>
        public byte BribeFrom;
        public int BribeOffer;
        public float BribeOfferLeft;

        /// <summary>Las últimas novedades (la ventana muestra las de número mayor al último visto).</summary>
        public readonly List<ArrestNews> News = new List<ArrestNews>();
    }
}
