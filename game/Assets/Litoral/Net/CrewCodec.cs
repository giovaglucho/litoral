using System;
using LiteNetLib.Utils;
using Litoral.Simulation.Fame;
using Litoral.Simulation.Groups;

namespace Litoral.Net
{
    /// <summary>F3 parte E: cómo viajan los pedidos del grupo y lo que cada uno ve de su fama, su grupo y su visita.</summary>
    public static class CrewCodec
    {
        public static void WriteRequest(NetDataWriter w, CrewRequestKind kind, byte target)
        {
            w.Put((byte)MessageType.CrewRequest);
            w.Put((byte)kind);
            w.Put(target);
        }

        /// <summary>Lee un pedido (el tipo ya se leyó). None si no se entiende.</summary>
        public static CrewRequestKind ReadRequest(NetDataReader r, out byte target)
        {
            target = 0;
            if (r.AvailableBytes < 2) return CrewRequestKind.None;
            var kind = (CrewRequestKind)r.GetByte();
            target = r.GetByte();
            return kind >= CrewRequestKind.Invite && kind <= CrewRequestKind.Leave ? kind : CrewRequestKind.None;
        }

        /// <summary>Lo que ve <paramref name="p"/>. La visita va en segundos enteros (cambia una vez por segundo).</summary>
        public static void Write(NetDataWriter w, ServerPlayer p, ServerCrews crews)
        {
            w.Put((byte)MessageType.Crew);
            FameState fame = p.Fame;
            CrewBook book = crews.Book;
            // Antes de ponerse el pasamontañas (sin sumar nada todavía) se muestra con qué fama arrancaría con el grupo de ahora.
            bool preview = fame != null && fame.Fresh && (p.Role == null || !p.Role.IsRobber);
            int size = preview ? book.SizeOf(p.Id) : fame != null ? fame.GroupSize : 1;
            int level = preview ? Math.Clamp(FameSystem.StartLevel(size, crews.Fame), 1, FameTuning.MaxLevel) : fame != null ? fame.Level : 1;
            w.Put((byte)level);
            w.Put((byte)Math.Round((fame != null && !preview ? FameSystem.Progress(fame, crews.Fame) : 0f) * 255f));
            w.Put(p.LevelUps);
            w.Put((byte)size);
            var members = book.Members(p.Id);
            w.Put((byte)members.Count);
            foreach (int id in members) w.Put((byte)id);
            w.Put((byte)book.InviteFrom(p.Id));
            w.Put((byte)Math.Ceiling(Math.Max(0f, book.InviteLeft(p.Id))));
            w.Put((byte)book.InvitedBy(p.Id));
            w.Put(p.CrewRequestsSeen);
            w.Put((byte)p.LastCrewRequest);
            w.Put((byte)p.LastCrewRefusal);
            w.Put((ushort)Math.Clamp((int)Math.Ceiling(p.VisitLeft), 0, ushort.MaxValue));
            w.Put((ushort)Math.Clamp((int)Math.Round(book.Tuning.VisitSeconds), 0, ushort.MaxValue));
            w.Put((ushort)Math.Clamp((int)Math.Round(book.Tuning.VisitWarnSeconds), 0, ushort.MaxValue));
            w.Put(p.Visiting);
            w.Put(p.SweepCount);
            int others = 0;
            foreach (int id in book.Grouped) if (id != p.Id && !book.SameGroup(id, p.Id)) others++;
            w.Put((byte)others);
            foreach (int id in book.Grouped) if (id != p.Id && !book.SameGroup(id, p.Id)) w.Put((byte)id);
        }

        /// <summary>Lee lo que mandó el servidor (el tipo ya se leyó).</summary>
        public static void Read(NetDataReader r, CrewView view)
        {
            view.FameLevel = r.GetByte();
            view.FameProgress = r.GetByte() / 255f;
            view.LevelUps = r.GetByte();
            view.FameGroupSize = r.GetByte();
            view.Members.Clear();
            int count = r.GetByte();
            for (int i = 0; i < count; i++) view.Members.Add(r.GetByte());
            view.InviteFrom = r.GetByte();
            view.InviteLeft = r.GetByte();
            view.InvitedTo = r.GetByte();
            view.RequestsSeen = r.GetUShort();
            view.LastRequest = (CrewRequestKind)r.GetByte();
            view.LastRefusal = (CrewRefusal)r.GetByte();
            view.VisitLeft = r.GetUShort();
            view.VisitSeconds = r.GetUShort();
            view.VisitWarnSeconds = r.GetUShort();
            view.InCity = r.GetBool();
            view.SweepCount = r.GetByte();
            view.Grouped.Clear();
            int grouped = r.GetByte();
            for (int i = 0; i < grouped; i++) view.Grouped.Add(r.GetByte());
        }
    }
}
