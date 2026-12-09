using System;
using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Police;

namespace Litoral.Net
{
    /// <summary>F3 parte C: cómo viaja lo del arresto de cada jugador (va solo si cambió).</summary>
    public static class ArrestCodec
    {
        /// <summary>Lo que ve <paramref name="p"/>: lo que hace, lo que le hacen, su estado, la orden y sus novedades.</summary>
        public static void Write(NetDataWriter w, ServerPlayer p, IEnumerable<ServerPlayer> players)
        {
            w.Put((byte)MessageType.Arrest);
            bool doing = p.Hold != null && p.Hold.Elapsed > 0f;
            w.Put((byte)(doing ? p.Hold.Kind : ArrestKind.None));
            w.Put((byte)(doing ? p.Hold.Target : 0));
            w.Put(Fraction(doing ? p.Hold.Progress : 0f));
            ServerPlayer from = null;
            foreach (ServerPlayer other in players)
            {
                if (other != p && other.Hold != null && other.Hold.Target == p.Id && other.Hold.Elapsed > 0f && (from == null || other.Hold.Progress > from.Hold.Progress)) from = other;
            }
            w.Put((byte)(from != null ? from.Hold.Kind : ArrestKind.None));
            w.Put(from != null ? from.Id : (byte)0);
            w.Put(Fraction(from != null ? from.Hold.Progress : 0f));
            RobberCustody c = p.Custody;
            w.Put((byte)(c != null ? c.Status : CustodyStatus.Free));
            w.Put(Tenths(c != null && c.Detained ? c.HandoverTimer : 0f));
            w.Put(c != null && c.Detained ? p.DetainedBy : (byte)0);
            w.Put(p.OrderTimer > 0f ? p.OrderedBy : (byte)0);
            w.Put(Tenths(p.OrderTimer));
            w.Put(Tenths(p.OrderCooldown));
            w.Put((byte)p.News.Count);
            foreach (ArrestNews n in p.News)
            {
                w.Put(n.Number);
                w.Put((byte)n.Kind);
                w.Put(n.Other ?? "", 40);
                w.Put(n.Other2 ?? "", 40);
                w.Put(n.Amount);
                w.Put(n.Bonus);
                w.Put(n.Report != null);
                if (n.Report == null) continue;
                ArrestReport r = n.Report;
                w.Put((byte)r.Reason);
                w.Put(r.LostCash);
                w.Put((ushort)Math.Clamp(r.LostItems, 0, ushort.MaxValue));
                w.Put(r.LostValue);
                w.Put(r.KeptEquipment);
                w.Put((byte)r.BagWidth);
                w.Put((byte)r.BagHeight);
            }
        }

        /// <summary>Lee lo que mandó el servidor (el tipo ya se leyó).</summary>
        public static void Read(NetDataReader r, ArrestView view)
        {
            view.Doing = (ArrestKind)r.GetByte();
            view.DoingTo = r.GetByte();
            view.DoingProgress = r.GetByte() / 255f;
            view.Suffering = (ArrestKind)r.GetByte();
            view.SufferingFrom = r.GetByte();
            view.SufferingProgress = r.GetByte() / 255f;
            view.Status = (CustodyStatus)r.GetByte();
            view.HandoverLeft = r.GetUShort() / 10f;
            view.DetainedBy = r.GetByte();
            view.OrderedBy = r.GetByte();
            view.OrderLeft = r.GetUShort() / 10f;
            view.OrderCooldown = r.GetUShort() / 10f;
            view.News.Clear();
            int count = r.GetByte();
            for (int i = 0; i < count; i++)
            {
                var n = new ArrestNews
                {
                    Number = r.GetUShort(),
                    Kind = (ArrestNewsKind)r.GetByte(),
                    Other = r.GetString(40),
                    Other2 = r.GetString(40),
                    Amount = r.GetInt(),
                    Bonus = r.GetBool(),
                };
                if (r.GetBool())
                {
                    n.Report = new ArrestReport
                    {
                        Reason = (ArrestReason)r.GetByte(),
                        LostCash = r.GetInt(),
                        LostItems = r.GetUShort(),
                        LostValue = r.GetInt(),
                        KeptEquipment = r.GetBool(),
                        BagWidth = r.GetByte(),
                        BagHeight = r.GetByte(),
                    };
                }
                view.News.Add(n);
            }
        }

        private static byte Fraction(float value) => (byte)Math.Clamp((int)Math.Round(value * 255f), 0, 255);

        /// <summary>Segundos en décimas (cambia el mensaje como mucho diez veces por segundo).</summary>
        private static ushort Tenths(float seconds) => (ushort)Math.Clamp((int)Math.Ceiling(seconds * 10f), 0, ushort.MaxValue);
    }
}
