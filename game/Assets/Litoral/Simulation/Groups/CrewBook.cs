using System;
using System.Collections.Generic;

namespace Litoral.Simulation.Groups
{
    /// <summary>
    /// F3 parte E: quién juega con quién (GDD: grupos de hasta 3). Se arma de a uno: uno invita, el otro acepta o rechaza.
    /// Si el que invita no tenía grupo, al aceptar se arma uno de dos; si tenía, el otro se suma. Si un grupo queda con uno
    /// solo, se deshace. Las reglas de cerca y del mismo rol las pone quien lo usa (necesitan posiciones y roles).
    /// </summary>
    public sealed class CrewBook
    {
        private readonly Dictionary<int, int> groupOf = new Dictionary<int, int>();
        private readonly Dictionary<int, List<int>> members = new Dictionary<int, List<int>>();
        private readonly Dictionary<int, PendingInvite> invites = new Dictionary<int, PendingInvite>();
        private readonly List<int> scratch = new List<int>();
        private int nextGroup = 1;

        private struct PendingInvite
        {
            public int From;
            public float Left;
        }

        public CrewBook(CrewTuning tuning)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public CrewTuning Tuning { get; }

        /// <summary>Cambió algún grupo (alguien entró o salió).</summary>
        public event Action<int, IReadOnlyList<int>> Changed;

        /// <summary>Número del grupo del jugador (0: juega solo).</summary>
        public int GroupOf(int player) => groupOf.TryGetValue(player, out int g) ? g : 0;

        /// <summary>Cuántos juegan juntos con él, contándolo (1 si juega solo).</summary>
        public int SizeOf(int player) => groupOf.TryGetValue(player, out int g) ? members[g].Count : 1;

        /// <summary>Los del grupo (él incluido), en el orden en que entraron; vacío si juega solo.</summary>
        public IReadOnlyList<int> Members(int player) =>
            groupOf.TryGetValue(player, out int g) ? (IReadOnlyList<int>)members[g] : Array.Empty<int>();

        /// <summary>Todos los que están en algún grupo.</summary>
        public IEnumerable<int> Grouped => groupOf.Keys;

        public bool SameGroup(int a, int b) => a != b && GroupOf(a) != 0 && GroupOf(a) == GroupOf(b);

        /// <summary>Quién lo invitó (0: nadie) y cuánto le queda a la invitación.</summary>
        public int InviteFrom(int player) => invites.TryGetValue(player, out PendingInvite i) ? i.From : 0;
        public float InviteLeft(int player) => invites.TryGetValue(player, out PendingInvite i) ? i.Left : 0f;

        /// <summary>A quién invitó él y todavía no contestó (0: a nadie).</summary>
        public int InvitedBy(int player)
        {
            foreach (KeyValuePair<int, PendingInvite> pair in invites)
            {
                if (pair.Value.From == player) return pair.Key;
            }
            return 0;
        }

        public CrewRefusal Invite(int from, int to)
        {
            if (from == to || from == 0 || to == 0) return CrewRefusal.NoOne;
            if (GroupOf(to) != 0) return CrewRefusal.HasGroup;
            if (SizeOf(from) >= Tuning.MaxSize) return CrewRefusal.Full;
            if (invites.ContainsKey(to)) return invites[to].From == from ? CrewRefusal.None : CrewRefusal.Pending;
            // Una invitación a la vez por cada uno que invita: la nueva reemplaza a la anterior.
            int previous = InvitedBy(from);
            if (previous != 0) invites.Remove(previous);
            invites[to] = new PendingInvite { From = from, Left = Tuning.InviteSeconds };
            return CrewRefusal.None;
        }

        public CrewRefusal Answer(int player, bool accept)
        {
            if (!invites.TryGetValue(player, out PendingInvite invite)) return CrewRefusal.NoInvite;
            invites.Remove(player);
            if (!accept) return CrewRefusal.None;
            if (GroupOf(player) != 0) return CrewRefusal.HasGroup;
            if (SizeOf(invite.From) >= Tuning.MaxSize) return CrewRefusal.Full;
            int g = GroupOf(invite.From);
            if (g == 0)
            {
                g = nextGroup++;
                members[g] = new List<int> { invite.From };
                groupOf[invite.From] = g;
            }
            members[g].Add(player);
            groupOf[player] = g;
            Changed?.Invoke(g, members[g]);
            return CrewRefusal.None;
        }

        /// <summary>Deja el grupo (y se borran sus invitaciones). Si quedó uno solo, el grupo se deshace.</summary>
        public CrewRefusal Leave(int player)
        {
            invites.Remove(player);
            int sent = InvitedBy(player);
            if (sent != 0) invites.Remove(sent);
            if (!groupOf.TryGetValue(player, out int g)) return CrewRefusal.NoGroup;
            groupOf.Remove(player);
            List<int> list = members[g];
            list.Remove(player);
            if (list.Count <= 1)
            {
                foreach (int last in list) groupOf.Remove(last);
                members.Remove(g);
                Changed?.Invoke(g, Array.Empty<int>());
            }
            else Changed?.Invoke(g, list);
            return CrewRefusal.None;
        }

        /// <summary>Pasa el tiempo: las invitaciones sin contestar se vencen.</summary>
        public void Tick(float deltaTime)
        {
            scratch.Clear();
            foreach (KeyValuePair<int, PendingInvite> pair in invites) scratch.Add(pair.Key);
            foreach (int to in scratch)
            {
                PendingInvite invite = invites[to];
                invite.Left -= deltaTime;
                if (invite.Left <= 0f) invites.Remove(to);
                else invites[to] = invite;
            }
        }
    }
}
