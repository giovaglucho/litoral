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
        /// <param name="offersAllowed">Ofertas de coima por arresto (de los datos).</param>
        public static void Write(NetDataWriter w, ServerPlayer p, IEnumerable<ServerPlayer> players, int offersAllowed = 2)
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
            w.Put(p.BankBalance);
            bool detained = c != null && c.Detained;
            w.Put(detained ? p.BribeAmount : 0);
            w.Put(Tenths(detained && p.BribeAmount > 0 ? p.BribeLeft : 0f));
            w.Put((byte)(detained ? Math.Max(0, offersAllowed - p.BribeOffers) : 0));
            w.Put(detained ? p.BribeLast : 0);
            ServerPlayer briber = null;
            foreach (ServerPlayer other in players)
            {
                if (other != p && other.BribeAmount > 0 && other.DetainedBy == p.Id && other.Custody != null && other.Custody.Detained) { briber = other; break; }
            }
            w.Put(briber != null ? briber.Id : (byte)0);
            w.Put(briber != null ? briber.BribeAmount : 0);
            w.Put(Tenths(briber != null ? briber.BribeLeft : 0f));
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
                w.Put((byte)r.FameBefore);
                w.Put((byte)r.FameAfter);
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
            view.Balance = r.GetInt();
            view.BribeAmount = r.GetInt();
            view.BribeLeft = r.GetUShort() / 10f;
            view.BribeOffersLeft = r.GetByte();
            view.BribeLast = r.GetInt();
            view.BribeFrom = r.GetByte();
            view.BribeOffer = r.GetInt();
            view.BribeOfferLeft = r.GetUShort() / 10f;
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
                        FameBefore = r.GetByte(),
                        FameAfter = r.GetByte(),
                    };
                }
                view.News.Add(n);
            }
        }

        public static void WriteRequest(NetDataWriter w, ArrestRequestKind kind, int amount)
        {
            w.Put((byte)MessageType.ArrestRequest);
            w.Put((byte)kind);
            w.Put(amount);
        }

        /// <summary>Lee un pedido (el tipo ya se leyó). None si no se entiende.</summary>
        public static ArrestRequestKind ReadRequest(NetDataReader r, out int amount)
        {
            amount = 0;
            if (r.AvailableBytes < 5) return ArrestRequestKind.None;
            var kind = (ArrestRequestKind)r.GetByte();
            amount = r.GetInt();
            return kind >= ArrestRequestKind.Balance && kind <= ArrestRequestKind.Reject ? kind : ArrestRequestKind.None;
        }

        private static byte Fraction(float value) => (byte)Math.Clamp((int)Math.Round(value * 255f), 0, 255);

        /// <summary>Segundos en décimas (cambia el mensaje como mucho diez veces por segundo).</summary>
        private static ushort Tenths(float seconds) => (ushort)Math.Clamp((int)Math.Ceiling(seconds * 10f), 0, ushort.MaxValue);
    }
}
