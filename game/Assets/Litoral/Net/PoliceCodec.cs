using LiteNetLib.Utils;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;

namespace Litoral.Net
{
    /// <summary>F3 parte B: cómo viajan los pedidos de la mesa de entradas y lo que cada jugador ve de la policía.</summary>
    public static class PoliceCodec
    {
        public static void WriteRequest(NetDataWriter w, PoliceRequestKind kind)
        {
            w.Put((byte)MessageType.PoliceRequest);
            w.Put((byte)kind);
        }

        /// <summary>Lee un pedido (el tipo ya se leyó). None si no se entiende.</summary>
        public static PoliceRequestKind ReadRequest(NetDataReader r)
        {
            if (r.AvailableBytes < 1) return PoliceRequestKind.None;
            var kind = (PoliceRequestKind)r.GetByte();
            return kind >= PoliceRequestKind.SignUp && kind <= PoliceRequestKind.Barrier ? kind : PoliceRequestKind.None;
        }

        /// <summary>Lo que ve <paramref name="p"/>: el cupo, su turno, la última respuesta y, de turno, la radio.</summary>
        public static void Write(NetDataWriter w, ServerPlayer p, ServerPolice police, int onDuty, bool callOpen = false)
        {
            w.Put((byte)MessageType.Police);
            w.Put((byte)onDuty);
            w.Put((byte)police.Tuning.Slots);
            w.Put(p.Duty.OnDuty);
            w.Put(p.Duty.ShiftEarnings);
            w.Put(p.Duty.PendingPay);
            w.Put(p.PoliceRequestsSeen);
            w.Put((byte)p.LastPoliceRequest);
            w.Put((byte)p.LastPoliceRefusal);
            w.Put(p.LastPolicePaid);
            w.Put(callOpen);
            w.Put(Tenths(p.Duty.ReinforceLeft));
            w.Put(Tenths(police.Barrier != null ? police.Barrier.DownLeft : 0f));
            w.Put(Tenths(police.Barrier != null ? police.Barrier.CooldownLeft : 0f));
            if (!p.Duty.OnDuty) return;
            w.Put((byte)police.Radio.Marks.Count);
            foreach (AlarmMark m in police.Radio.Marks)
            {
                w.Put(m.Id);
                w.Put(m.Center.X);
                w.Put(m.Center.Y);
                w.Put(m.Center.Z);
                w.Put(m.Radius);
                w.Put(m.Place ?? "", 60);
                w.Put(m.Time);
            }
            w.Put((byte)police.Radio.Log.Count);
            foreach ((double time, string text) in police.Radio.Log)
            {
                w.Put(time);
                w.Put(text ?? "", 120);
            }
        }

        /// <summary>Segundos en décimas (cambia el mensaje como mucho diez veces por segundo).</summary>
        private static ushort Tenths(float seconds) => (ushort)System.Math.Clamp((int)System.Math.Ceiling(seconds * 10f), 0, ushort.MaxValue);

        /// <summary>Lee lo que mandó el servidor (el tipo ya se leyó).</summary>
        public static void Read(NetDataReader r, PoliceView view)
        {
            view.OnDutyCount = r.GetByte();
            view.Slots = r.GetByte();
            view.OnDuty = r.GetBool();
            view.ShiftEarnings = r.GetInt();
            view.PendingPay = r.GetInt();
            view.RequestsSeen = r.GetUShort();
            view.LastRequest = (PoliceRequestKind)r.GetByte();
            view.LastRefusal = (PoliceRefusal)r.GetByte();
            view.LastPaid = r.GetInt();
            view.CallOpen = r.GetBool();
            view.ReinforceLeft = r.GetUShort() / 10f;
            view.BarrierLeft = r.GetUShort() / 10f;
            view.BarrierCooldown = r.GetUShort() / 10f;
            view.Marks.Clear();
            view.Log.Clear();
            if (!view.OnDuty) return;
            int marks = r.GetByte();
            for (int i = 0; i < marks; i++)
            {
                view.Marks.Add(new AlarmMark
                {
                    Id = r.GetUShort(),
                    Center = new Vec3(r.GetFloat(), r.GetFloat(), r.GetFloat()),
                    Radius = r.GetFloat(),
                    Place = r.GetString(60),
                    Time = r.GetDouble(),
                });
            }
            int lines = r.GetByte();
            for (int i = 0; i < lines; i++) view.Log.Add((r.GetDouble(), r.GetString(120)));
        }
    }
}
