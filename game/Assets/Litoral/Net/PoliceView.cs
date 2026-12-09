using System.Collections.Generic;
using Litoral.Simulation.Police;

namespace Litoral.Net
{
    /// <summary>F3 parte B: lo que una ventana sabe de la policía (lo manda el servidor en el mensaje <see cref="MessageType.Police"/>).</summary>
    public sealed class PoliceView
    {
        /// <summary>Policías de turno ahora y cupo.</summary>
        public int OnDutyCount;
        public int Slots;

        /// <summary>El propio turno.</summary>
        public bool OnDuty;
        public int ShiftEarnings;
        public int PendingPay;

        /// <summary>Respuesta de la mesa: cuántos pedidos se atendieron, el último y cómo salió.</summary>
        public ushort RequestsSeen;
        public PoliceRequestKind LastRequest;
        public PoliceRefusal LastRefusal;
        public int LastPaid;

        /// <summary>F3 parte D: la Ciudad pide refuerzos; el bono propio del refuerzo (segundos).</summary>
        public bool CallOpen;
        public float ReinforceLeft;

        /// <summary>F3 parte D: la barrera del Paso: segundos que le quedan baja y hasta poder volver a bajarla.</summary>
        public float BarrierLeft;
        public float BarrierCooldown;

        /// <summary>Solo de turno: las marcas de alarma y el registro.</summary>
        public readonly List<AlarmMark> Marks = new List<AlarmMark>();
        public readonly List<(double time, string text)> Log = new List<(double, string)>();
    }
}
