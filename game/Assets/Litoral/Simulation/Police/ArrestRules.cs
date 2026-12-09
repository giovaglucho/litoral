using System;
using Litoral.Simulation.Custody;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte C: las reglas del arresto entre jugadores (GDD §4 y §6), sin motor: qué acción corresponde entre dos
    /// jugadores, cuánto tarda y cuánto le paga al policía. Siempre hay una salida "menos mala": rendido se pierde solo lo
    /// de la mochila; reducido sin rendirse, también el equipo.
    /// </summary>
    public static class ArrestRules
    {
        /// <summary>
        /// Qué puede hacer el que mantiene E con el otro. Un policía: esposar al ladrón rendido o en el piso, reducir al que
        /// está libre. Un ladrón (no policía): cortar el arresto de un esposado que espera la entrega. Nada más.
        /// </summary>
        public static ArrestKind KindFor(bool actorPolice, bool actorRobber, bool actorFree, bool targetRobber, CustodyStatus target)
        {
            if (!actorFree) return ArrestKind.None;
            if (actorPolice)
            {
                if (!targetRobber) return ArrestKind.None;
                if (target == CustodyStatus.Surrendered || target == CustodyStatus.Downed) return ArrestKind.Cuff;
                return target == CustodyStatus.Free ? ArrestKind.Reduce : ArrestKind.None;
            }
            return actorRobber && target == CustodyStatus.Detained ? ArrestKind.Cut : ArrestKind.None;
        }

        public static float Seconds(ArrestKind kind, PoliceTuning tuning)
        {
            switch (kind)
            {
                case ArrestKind.Cuff: return tuning.CuffSeconds;
                case ArrestKind.Reduce: return tuning.ReduceSeconds;
                case ArrestKind.Cut: return tuning.CutSeconds;
                default: return 0f;
            }
        }

        /// <summary>Lo que paga el arresto: al azar entre el mínimo y el máximo (redondeado a 100), más el bono del "¡rendite!".</summary>
        public static int ArrestPay(PoliceTuning tuning, double random01, bool ordered)
        {
            int min = Math.Min(tuning.ArrestPayMin, tuning.ArrestPayMax);
            int max = Math.Max(tuning.ArrestPayMin, tuning.ArrestPayMax);
            double raw = min + (max - min) * Math.Clamp(random01, 0.0, 1.0);
            if (ordered) raw *= 1.0 + tuning.OrderBonus;
            return (int)Math.Round(raw / 100.0) * 100;
        }

        /// <summary>F3 parte D: con el bono del refuerzo activo, el pago sube (redondeado a 100).</summary>
        public static int WithReinforce(PoliceTuning tuning, int pay, bool reinforcing) =>
            reinforcing && pay > 0 ? (int)Math.Round(pay * (1.0 + tuning.ReinforceBonus) / 100.0) * 100 : pay;

        /// <summary>Lo que paga secuestrar la mochila: solo si llevaba algo.</summary>
        public static int SeizePay(PoliceTuning tuning, int seizedValue) => seizedValue > 0 ? tuning.SeizePay : 0;
    }
}
