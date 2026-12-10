using System;
using System.Collections.Generic;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Fame;
using Litoral.Simulation.Groups;
using Litoral.Simulation.Roles;

namespace Litoral.Net
{
    /// <summary>
    /// F3 parte E: la fama, los grupos y la visita, en el servidor.
    /// - Fama (GDD §5): sube por los delitos de la visita (abrir un mueble o una caja fuerte, escaparse de un golpe con algo
    ///   encima, cortarle el arresto a otro). Arranca según con cuántos se juega al ponerse el pasamontañas (4 solo, 2 pareja,
    ///   1 grupo de 3); salir de la Ciudad o caer la vuelve al arranque. Da botín extra (y, en F4, mejor precio).
    /// - Grupos de hasta 3, del mismo rol: uno invita (cerca) y el otro acepta. La policía juega sola por ahora.
    /// - Visita (GDD C1): cada uno tiene un reloj desde que entra a la Ciudad; al llegar a cero, el rastrillaje lo saca.
    /// </summary>
    public sealed class ServerCrews
    {
        /// <summary>Lo que se le perdona a la distancia de la invitación por la demora (lo ve un poco atrás).</summary>
        public const float DistanceMargin = 1f;

        public ServerCrews(FameTuning fame, CrewTuning crew)
        {
            Fame = fame ?? throw new ArgumentNullException(nameof(fame));
            Book = new CrewBook(crew);
        }

        public FameTuning Fame { get; }
        public CrewBook Book { get; }
        public CrewTuning Tuning => Book.Tuning;

        /// <summary>Dónde no corre la visita aunque para los roles sea Ciudad (el Parador, zona segura). Null: en ningún lado.</summary>
        public Func<Litoral.Simulation.Mathematics.Vec3, bool> SafeZone { get; set; }

        /// <summary>El rastrillaje: qué le pasa al que se le terminó la visita (lo pone el mundo: cae, termina el turno, sale).</summary>
        public Action<ServerPlayer> Sweep { get; set; }

        /// <summary>Para el registro del servidor.</summary>
        public event Action<string> Log;

        /// <summary>Delitos que sumaron fama (para las pruebas).</summary>
        public int Crimes { get; private set; }

        /// <summary>Un jugador nuevo: fama de arranque y la visita entera.</summary>
        public void Joined(ServerPlayer p)
        {
            p.Fame = new FameState(Fame, 1);
            p.VisitLeft = Tuning.VisitSeconds;
        }

        /// <summary>Se fue de la partida: deja el grupo.</summary>
        public void Left(ServerPlayer p, IEnumerable<ServerPlayer> players)
        {
            IReadOnlyList<int> before = Copy(Book.Members(p.Id));
            if (Book.Leave(p.Id) == CrewRefusal.None) Log?.Invoke($"{p.Name} dejó el grupo (se fue){Rest(before, p.Id, players)}");
        }

        /// <summary>Un tick: vencen las invitaciones y corre el reloj de la visita de los que están en la Ciudad.</summary>
        public void Tick(IEnumerable<ServerPlayer> players, float deltaTime)
        {
            Book.Tick(deltaTime);
            foreach (ServerPlayer p in players)
            {
                bool visiting = p.Role != null && p.Role.InCity && (SafeZone == null || !SafeZone(p.State.Position));
                if (!visiting)
                {
                    // Volver al Parador (zona segura) también es salir de la Ciudad: la fama y el reloj vuelven al arranque.
                    if (p.Visiting) LeftCity(p);
                    p.Visiting = false;
                    p.VisitLeft = Tuning.VisitSeconds;
                    p.Swept = false;
                    continue;
                }
                p.Visiting = true;
                if (p.Swept || (p.Custody != null && p.Custody.InReport)) continue;
                p.VisitLeft = Math.Max(0f, p.VisitLeft - deltaTime);
                if (p.VisitLeft > 0f) continue;
                p.Swept = true;
                p.SweepCount++;
                Log?.Invoke($"Rastrillaje: a {p.Name} se le terminó la visita ({RoleName(p)})");
                Sweep?.Invoke(p);
            }
        }

        /// <summary>Cambió el rol: al ponerse el pasamontañas arranca la fama del grupo; el que entra de turno deja el grupo.</summary>
        public void RoleChanged(ServerPlayer p, RoleEvent e, IEnumerable<ServerPlayer> players)
        {
            if (p.Fame == null) return;
            if (e == RoleEvent.BecameRobber)
            {
                bool fresh = p.Fame.Fresh;
                FameSystem.Start(p.Fame, Book.SizeOf(p.Id), Fame);
                Log?.Invoke(fresh ? $"{p.Name} es ladrón: fama {p.Fame.Level} ({Mode(p.Fame.GroupSize)})" : $"{p.Name} es ladrón otra vez: conserva fama {p.Fame.Level}");
            }
            if (e == RoleEvent.BecamePolice && Book.GroupOf(p.Id) != 0)
            {
                IReadOnlyList<int> before = Copy(Book.Members(p.Id));
                Book.Leave(p.Id);
                Log?.Invoke($"{p.Name} entró de turno y dejó el grupo{Rest(before, p.Id, players)}");
            }
        }

        /// <summary>Salió de la Ciudad: la fama vuelve al arranque (y la visita, a la entera: lo hace el reloj).</summary>
        public void LeftCity(ServerPlayer p)
        {
            if (p.Fame == null) return;
            int before = p.Fame.Level;
            FameSystem.Reset(p.Fame, Fame);
            p.Fame.Events.Clear();
            if (before != p.Fame.Level) Log?.Invoke($"{p.Name} salió de la Ciudad: fama de {before} a {p.Fame.Level}");
        }

        /// <summary>Cayó preso (o lo barrió el rastrillaje): la fama vuelve al arranque y va al parte.</summary>
        public void Caught(ServerPlayer p, ArrestReport report)
        {
            if (p.Fame == null) return;
            report.FameBefore = p.Fame.Level;
            FameSystem.Reset(p.Fame, Fame);
            p.Fame.Events.Clear();
            report.FameAfter = p.Fame.Level;
        }

        /// <summary>Un delito: si es ladrón, suma los puntos (y cuenta si subió de nivel).</summary>
        public void Crime(ServerPlayer p, float points, string what)
        {
            if (p == null || p.Fame == null || p.Role == null || !p.Role.IsRobber || points <= 0f) return;
            int before = p.Fame.Level;
            FameSystem.Crime(p.Fame, points, Fame);
            p.Fame.Events.Clear();
            Crimes++;
            if (p.Fame.Level > before) p.LevelUps = (byte)(p.LevelUps + p.Fame.Level - before);
            Log?.Invoke($"{p.Name} {what}: +{points:0.#} de fama ({p.Fame.Points:0.#} puntos, nivel {p.Fame.Level})");
        }

        /// <summary>Chance de un objeto extra al abrir un mueble (solo el ladrón, según su fama).</summary>
        public float ExtraLootChance(ServerPlayer p) =>
            p != null && p.Fame != null && p.Role != null && p.Role.IsRobber ? FameSystem.ExtraLootChance(p.Fame, Fame) : 0f;

        /// <summary>Un pedido de una ventana: invitar a alguien, contestar o dejar el grupo.</summary>
        public CrewRefusal Request(ServerPlayer p, CrewRequestKind kind, byte target, IEnumerable<ServerPlayer> players)
        {
            CrewRefusal refusal = Decide(p, kind, target, players);
            p.CrewRequestsSeen++;
            p.LastCrewRequest = kind;
            p.LastCrewRefusal = refusal;
            return refusal;
        }

        private CrewRefusal Decide(ServerPlayer p, CrewRequestKind kind, byte target, IEnumerable<ServerPlayer> players)
        {
            switch (kind)
            {
                case CrewRequestKind.Invite:
                {
                    ServerPlayer other = null;
                    foreach (ServerPlayer q in players) if (q.Id == target && q != p) other = q;
                    if (other == null) return CrewRefusal.NoOne;
                    if (!SameRole(p, other)) return CrewRefusal.OtherRole;
                    if ((other.State.Position - p.State.Position).HorizontalLength > Tuning.InviteDistance + DistanceMargin) return CrewRefusal.TooFar;
                    CrewRefusal refusal = Book.Invite(p.Id, other.Id);
                    if (refusal == CrewRefusal.None) Log?.Invoke($"{p.Name} invita a {other.Name} al grupo");
                    return refusal;
                }
                case CrewRequestKind.Accept:
                case CrewRequestKind.Reject:
                {
                    int from = Book.InviteFrom(p.Id);
                    ServerPlayer inviter = null;
                    foreach (ServerPlayer q in players) if (q.Id == from) inviter = q;
                    bool accept = kind == CrewRequestKind.Accept;
                    if (accept && inviter != null && !SameRole(p, inviter))
                    {
                        Book.Answer(p.Id, false);
                        return CrewRefusal.OtherRole;
                    }
                    CrewRefusal refusal = Book.Answer(p.Id, accept);
                    if (refusal == CrewRefusal.None)
                    {
                        Log?.Invoke(accept ? $"{p.Name} entró al grupo de {inviter?.Name}: ahora son {Book.SizeOf(p.Id)}{Names(Book.Members(p.Id), players)}"
                            : $"{p.Name} rechazó la invitación de {inviter?.Name}");
                    }
                    return refusal;
                }
                case CrewRequestKind.Leave:
                {
                    IReadOnlyList<int> before = Copy(Book.Members(p.Id));
                    CrewRefusal refusal = Book.Leave(p.Id);
                    if (refusal == CrewRefusal.None) Log?.Invoke($"{p.Name} dejó el grupo{Rest(before, p.Id, players)}");
                    return refusal;
                }
                default:
                    return CrewRefusal.NoOne;
            }
        }

        /// <summary>Mismo rol (vecino con vecino, ladrón con ladrón, sin rol con sin rol); la policía juega sola.</summary>
        public static bool SameRole(ServerPlayer a, ServerPlayer b)
        {
            if (a.Role == null || b.Role == null) return true;
            if (a.Role.IsPolice || b.Role.IsPolice) return false;
            return a.Role.Role == b.Role.Role;
        }

        private static string Mode(int size) => size <= 1 ? "solo" : size == 2 ? "en pareja" : "en grupo de " + size;

        private static string RoleName(ServerPlayer p) =>
            p.Role == null || !p.Role.InCity ? "sin rol" : p.Role.IsPolice ? "policía" : p.Role.IsRobber ? "ladrón" : "vecino";

        private static IReadOnlyList<int> Copy(IReadOnlyList<int> list) => new List<int>(list);

        private string Rest(IReadOnlyList<int> before, int who, IEnumerable<ServerPlayer> players)
        {
            var rest = new List<int>();
            foreach (int id in before) if (id != who) rest.Add(id);
            if (rest.Count == 0) return "";
            return rest.Count == 1 ? $" (el grupo se deshace{Names(rest, players)})" : $" (quedan {rest.Count}{Names(rest, players)})";
        }

        private static string Names(IReadOnlyList<int> ids, IEnumerable<ServerPlayer> players)
        {
            var names = new List<string>();
            foreach (int id in ids)
            {
                foreach (ServerPlayer q in players) if (q.Id == id) names.Add(q.Name);
            }
            return names.Count == 0 ? "" : ": " + string.Join(", ", names);
        }
    }
}
