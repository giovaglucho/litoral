using System;
using System.Collections.Generic;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.Robbery;

namespace Litoral.Net
{
    /// <summary>
    /// F3 parte C: el arresto entre jugadores, en el servidor (GDD §4 "Intervenir" y §6).
    /// - Rendirse: el ladrón mantiene X quieto y levanta las manos (lo decide el servidor con los mismos números que la ventana).
    /// - "¡Rendite!": el policía lo grita (F); los ladrones cerca lo escuchan y, si caen antes de que se pase, el arresto paga más.
    /// - Esposar (rendido o en el piso, corto) o reducir (libre, pegado y más largo; si se aleja, se corta): mantener E al lado.
    /// - El esposado espera la entrega; mientras, otro ladrón le puede cortar el arresto (mantener E a su lado).
    /// - En la entrega cae preso: se le secuestra la mochila (y el equipo, si no se rindió), ve el parte y el policía cobra.
    /// La distancia se mide donde el que mantiene E veía al otro (igual que los choques): con demora, lo que ve es lo que vale.
    /// </summary>
    public sealed class ServerArrests
    {
        /// <summary>Novedades que guarda cada jugador (las últimas; la ventana muestra las que no vio).</summary>
        public const int NewsKept = 4;

        /// <summary>Si la ventana no lo lleva a ningún lado, a los cuántos segundos de parte se lo libera igual.</summary>
        public const float ReportTimeout = 60f;

        private readonly Random random;
        private readonly List<ServerPlayer> scratch = new List<ServerPlayer>();

        public ServerArrests(PoliceTuning tuning, CustodyTuning custody, int seed = 1)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Custody = custody ?? throw new ArgumentNullException(nameof(custody));
            random = new Random(seed);
        }

        public PoliceTuning Tuning { get; }
        public CustodyTuning Custody { get; }

        /// <summary>Lo que se secuestra al caer preso: vacía la mochila (y termina el golpe en curso). Devuelve lo que valía.</summary>
        public Func<ServerPlayer, int> Seize { get; set; }

        /// <summary>Para el registro del servidor.</summary>
        public event Action<string> Log;

        /// <summary>Un aviso para todos ("X arrestó a Y").</summary>
        public event Action<string> Announce;

        /// <summary>Una línea para la radio de la policía.</summary>
        public event Action<string> Radio;

        /// <summary>F3 parte E: cayó preso (o lo barrió el rastrillaje): la fama vuelve al arranque y va al parte.</summary>
        public Action<ServerPlayer, ArrestReport> Caught { get; set; }

        /// <summary>F3 parte E: un ladrón le cortó el arresto a otro (suma fama).</summary>
        public Action<ServerPlayer> CutDone { get; set; }

        /// <summary>Servidor de prueba: todos con este saldo en la cuenta (−1: el que informa cada ventana).</summary>
        public int TestBalance { get; set; } = -1;

        public int Arrests { get; private set; }
        public int Bribes { get; private set; }
        public int Cuts { get; private set; }
        public int Escapes { get; private set; }

        /// <summary>Un control de un jugador (después de moverse): la rendición con X, como en la ventana.</summary>
        public void StepPlayer(ServerPlayer p, float deltaTime)
        {
            RobberCustody c = Ensure(p);
            if (c.InReport || c.Detained) return;
            bool robber = p.Role != null && p.Role.IsRobber;
            bool holding = p.SurrenderHeld && (robber || c.Status != CustodyStatus.Free);
            CustodySystem.Tick(c, Custody, holding, p.State.Velocity.HorizontalLength, deltaTime);
            foreach (CustodyEvent e in c.Events)
            {
                if (e == CustodyEvent.Surrendered) Log?.Invoke($"{p.Name} se rindió (manos arriba)");
                if (e == CustodyEvent.HandsDown) Log?.Invoke($"{p.Name} bajó las manos");
            }
        }

        public RobberCustody Ensure(ServerPlayer p) => p.Custody ??= new RobberCustody(Custody);

        /// <summary>Un tick del servidor: órdenes, acciones de mantener E, entregas y partes viejos.</summary>
        public void Tick(IEnumerable<ServerPlayer> players, float deltaTime, double now, float maxViewAge)
        {
            scratch.Clear();
            scratch.AddRange(players);
            foreach (ServerPlayer p in scratch) Ensure(p);
            foreach (ServerPlayer p in scratch) Orders(p, deltaTime);
            foreach (ServerPlayer p in scratch) Hold(p, deltaTime, now, maxViewAge);
            foreach (ServerPlayer p in scratch)
            {
                RobberCustody c = p.Custody;
                if (c.Detained)
                {
                    if (p.BribeAmount > 0)
                    {
                        // F3 parte D: con una coima esperando respuesta, la entrega se frena.
                        p.BribeLeft -= deltaTime;
                        if (p.BribeLeft <= 0f) Answer(p, false, true);
                        continue;
                    }
                    CustodySystem.Tick(c, Custody, false, 0f, deltaTime);
                    if (c.Events.Contains(CustodyEvent.HandoverDue)) Handover(p);
                }
                else if (c.InReport)
                {
                    p.ReportAge += deltaTime;
                    if (p.ReportAge >= ReportTimeout) CustodySystem.Respawn(c, Custody);
                }
            }
        }

        /// <summary>Un jugador se va de la partida: si estaba esposado, la entrega es ya (desconectarse no salva a nadie).</summary>
        public void Leaving(ServerPlayer p, IEnumerable<ServerPlayer> players)
        {
            if (p.Custody != null && p.Custody.Detained) Handover(p);
            foreach (ServerPlayer other in players)
            {
                if (other.Hold != null && other.Hold.Target == p.Id) other.Hold = null;
            }
        }

        /// <summary>Volvió a aparecer en el lugar elegido (la ventana lo llevó fuera de la Ciudad).</summary>
        public void Respawned(ServerPlayer p)
        {
            if (p.Custody == null || !p.Custody.InReport) return;
            CustodySystem.Respawn(p.Custody, Custody);
            Log?.Invoke($"{p.Name} reapareció después del parte");
        }

        // ------------------------------------------------------------------ "¡rendite!"

        private void Orders(ServerPlayer p, float deltaTime)
        {
            p.OrderTimer = Math.Max(0f, p.OrderTimer - deltaTime);
            p.OrderCooldown = Math.Max(0f, p.OrderCooldown - deltaTime);
            if (!p.OrderPressed) return;
            p.OrderPressed = false;
            if (p.Role == null || !p.Role.IsPolice || p.OrderCooldown > 0f || p.Custody.Status != CustodyStatus.Free)
            {
                Log?.Invoke($"{p.Name} gritó \"¡rendite!\" pero no vale (policía: {p.Role?.IsPolice}, espera {p.OrderCooldown:0.0} s)");
                return;
            }
            p.OrderCooldown = Tuning.OrderCooldown;
            int heard = 0;
            foreach (ServerPlayer robber in scratch)
            {
                if (robber == p || robber.Role == null || !robber.Role.IsRobber || robber.Role.IsPolice) continue;
                if (robber.Custody.Detained || robber.Custody.InReport) continue;
                if ((robber.State.Position - p.State.Position).HorizontalLength > Tuning.OrderRange) continue;
                robber.OrderedBy = p.Id;
                robber.OrderTimer = Tuning.OrderSeconds;
                AddNews(robber, new ArrestNews { Kind = ArrestNewsKind.OrderReceived, Other = p.Name });
                heard++;
            }
            AddNews(p, new ArrestNews { Kind = ArrestNewsKind.OrderGiven, Amount = heard });
            Log?.Invoke($"{p.Name} gritó \"¡rendite!\" ({heard} ladrones lo escucharon)");
        }

        // ------------------------------------------------------------------ esposar, reducir, cortar

        private void Hold(ServerPlayer actor, float deltaTime, double now, float maxViewAge)
        {
            if (!actor.ArrestHeld)
            {
                actor.Hold = null;
                return;
            }
            ServerPlayer target = null;
            ArrestKind kind = ArrestKind.None;
            if (actor.Hold != null)
            {
                target = Find(actor.Hold.Target);
                kind = target != null ? KindFor(actor, target) : ArrestKind.None;
                bool reach = target != null && Distance(actor, target, now, maxViewAge) <= Tuning.ReachDistance;
                if (kind == actor.Hold.Kind)
                {
                    HoldResult result = actor.Hold.Tick(true, reach, deltaTime);
                    if (result == HoldResult.Completed) Complete(actor, target, kind);
                    else if (result == HoldResult.Cancelled) Broken(actor, target);
                    if (result != HoldResult.InProgress) actor.Hold = null;
                    return;
                }
                // Cambió lo que corresponde (el reducido levantó las manos: ahora es esposar) o el otro ya no vale.
                actor.Hold = null;
                if (kind == ArrestKind.None || !reach) return;
            }
            else
            {
                target = Nearest(actor, now, maxViewAge, out kind);
                if (target == null) return;
            }
            actor.Hold = new ArrestHold(kind, target.Id, ArrestRules.Seconds(kind, Tuning));
            Log?.Invoke($"{actor.Name} empieza: {kind} a {target.Name}");
            if (actor.Hold.Tick(true, true, deltaTime) == HoldResult.Completed)
            {
                Complete(actor, target, kind);
                actor.Hold = null;
            }
        }

        private ArrestKind KindFor(ServerPlayer actor, ServerPlayer target)
        {
            if (actor.Role == null || target.Role == null || target == actor) return ArrestKind.None;
            return ArrestRules.KindFor(actor.Role.IsPolice, actor.Role.IsRobber && !actor.Role.IsPolice, actor.Custody.Status == CustodyStatus.Free,
                target.Role.IsRobber && !target.Role.IsPolice, target.Custody.Status);
        }

        private ServerPlayer Nearest(ServerPlayer actor, double now, float maxViewAge, out ArrestKind kind)
        {
            kind = ArrestKind.None;
            ServerPlayer best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (ServerPlayer other in scratch)
            {
                ArrestKind k = KindFor(actor, other);
                if (k == ArrestKind.None) continue;
                float d = Distance(actor, other, now, maxViewAge);
                if (d > Tuning.ReachDistance || d >= bestDistance) continue;
                best = other;
                bestDistance = d;
                kind = k;
            }
            return best;
        }

        /// <summary>Distancia horizontal entre el que mantiene E y el otro, donde él lo veía (si el dato es reciente).</summary>
        private static float Distance(ServerPlayer actor, ServerPlayer target, double now, float maxViewAge)
        {
            Vec3 at = target.State.Position;
            double view = actor.LastView;
            if (view >= 0 && view <= now && now - view <= maxViewAge && target.History.Sample(view, out PlayerSnapshot seen)) at = seen.Position;
            return (at - actor.State.Position).HorizontalLength;
        }

        private ServerPlayer Find(int id)
        {
            foreach (ServerPlayer p in scratch) if (p.Id == id) return p;
            return null;
        }

        private void Complete(ServerPlayer actor, ServerPlayer target, ArrestKind kind)
        {
            if (kind == ArrestKind.Cut)
            {
                ServerPlayer officer = Find(target.DetainedBy);
                CustodySystem.Release(target.Custody);
                target.DetainedBy = 0;
                ClearBribe(target);
                Cuts++;
                CutDone?.Invoke(actor);
                AddNews(target, new ArrestNews { Kind = ArrestNewsKind.CutFree, Other = actor.Name });
                AddNews(actor, new ArrestNews { Kind = ArrestNewsKind.CutDone, Other = target.Name });
                if (officer != null) AddNews(officer, new ArrestNews { Kind = ArrestNewsKind.CutLost, Other = target.Name, Other2 = actor.Name });
                Log?.Invoke($"{actor.Name} le cortó el arresto a {target.Name}");
                Radio?.Invoke($"{actor.Name} le cortó el arresto a {target.Name}");
                Announce?.Invoke($"{actor.Name} le cortó el arresto a {target.Name}.");
                return;
            }
            bool ordered = target.OrderTimer > 0f;
            if (!CustodySystem.Detain(target.Custody, Tuning.HandoverSeconds)) return;
            target.DetainedBy = actor.Id;
            target.DetainedOrdered = ordered;
            ClearBribe(target);
            target.Hold = null;
            AddNews(actor, new ArrestNews { Kind = ArrestNewsKind.DetainedSomeone, Other = target.Name, Bonus = ordered });
            AddNews(target, new ArrestNews { Kind = ArrestNewsKind.Detained, Other = actor.Name, Bonus = kind == ArrestKind.Cuff });
            string how = kind == ArrestKind.Cuff ? "esposó" : "redujo y esposó";
            Log?.Invoke($"{actor.Name} {how} a {target.Name}{(ordered ? " (con la orden de rendirse)" : "")}");
            Radio?.Invoke($"{actor.Name} {how} a {target.Name}");
        }

        /// <summary>Se cortó una acción: si era reducir y ya iba avanzada, el ladrón se escapó.</summary>
        private void Broken(ServerPlayer actor, ServerPlayer target)
        {
            if (actor.Hold.Kind != ArrestKind.Reduce || target == null) return;
            Escapes++;
            AddNews(actor, new ArrestNews { Kind = ArrestNewsKind.Escaped, Other = target.Name });
            AddNews(target, new ArrestNews { Kind = ArrestNewsKind.GotAway, Other = actor.Name });
            Log?.Invoke($"{target.Name} se le escapó a {actor.Name} mientras lo reducía");
        }

        // ------------------------------------------------------------------ la entrega

        /// <summary>Terminó la demora: cae preso. Se secuestra la mochila (y el equipo si no se rindió), parte y pago.</summary>
        private void Handover(ServerPlayer p)
        {
            RobberCustody c = p.Custody;
            ServerPlayer officer = Find(p.DetainedBy);
            var report = new ArrestReport
            {
                LostCash = p.Bag != null ? p.Bag.Cash : 0,
                LostItems = p.Bag != null ? p.Bag.Grid.CountExceptCash : 0,
            };
            bool keep = CustodySystem.KeepsEquipment(c);
            report.LostValue = Seize != null ? Seize(p) : p.Bag?.Clear() ?? 0;
            report.KeptEquipment = keep;
            if (p.Bag != null && p.Bag.Upgraded)
            {
                report.BagWidth = p.Bag.Grid.Width;
                report.BagHeight = p.Bag.Grid.Height;
                if (!keep) p.Bag.LoseEquipment();
            }
            CustodySystem.Cuff(c, report);
            p.ReportAge = 0f;
            p.OrderTimer = 0f;
            Arrests++;
            Caught?.Invoke(p, report);
            AddNews(p, new ArrestNews { Kind = ArrestNewsKind.Arrested, Other = officer?.Name ?? "", Report = report });

            int paid = 0;
            if (officer != null && officer.Duty.OnDuty)
            {
                int pay = ArrestRules.ArrestPay(Tuning, random.NextDouble(), p.DetainedOrdered) + ArrestRules.SeizePay(Tuning, report.LostValue);
                pay = ArrestRules.WithReinforce(Tuning, pay, officer.Duty.Reinforcing);
                paid = PoliceDeskSystem.Earn(officer.Duty, pay, Tuning);
                AddNews(officer, new ArrestNews { Kind = ArrestNewsKind.ArrestPaid, Other = p.Name, Amount = paid, Bonus = p.DetainedOrdered });
            }
            string seized = report.LostValue > 0 ? $"; secuestró {report.LostValue}" : "";
            Log?.Invoke($"{p.Name} cayó preso ({report.Reason}, {(keep ? "conserva" : "pierde")} el equipo{seized}); " +
                $"{officer?.Name ?? "nadie"} cobra {paid}{(p.DetainedOrdered ? " (con el bono del ¡rendite!)" : "")}");
            Radio?.Invoke($"{officer?.Name ?? "La policía"} entregó a {p.Name}{(report.LostValue > 0 ? " y secuestró la mochila" : "")}");
            Announce?.Invoke($"{p.Name} cayó preso{(officer != null ? $": lo arrestó {officer.Name}" : "")}.");
            p.DetainedBy = 0;
            p.DetainedOrdered = false;
            ClearBribe(p);
        }

        // ------------------------------------------------------------------ el rastrillaje (F3 parte E)

        /// <summary>
        /// Se le terminó la visita siendo ladrón: cae como si se desconectara. Pierde lo de la mochila y conserva el equipo;
        /// el parte dice "rastrillaje". Si ya estaba esposado, la entrega sigue igual.
        /// </summary>
        public void Sweep(ServerPlayer p)
        {
            RobberCustody c = Ensure(p);
            if (c.InReport || c.Detained) return;
            var report = new ArrestReport
            {
                LostCash = p.Bag != null ? p.Bag.Cash : 0,
                LostItems = p.Bag != null ? p.Bag.Grid.CountExceptCash : 0,
            };
            report.LostValue = Seize != null ? Seize(p) : p.Bag?.Clear() ?? 0;
            report.KeptEquipment = true;
            if (p.Bag != null && p.Bag.Upgraded)
            {
                report.BagWidth = p.Bag.Grid.Width;
                report.BagHeight = p.Bag.Grid.Height;
            }
            CustodySystem.Cuff(c, report);
            report.Reason = ArrestReason.Sweep;
            p.ReportAge = 0f;
            p.OrderTimer = 0f;
            p.Hold = null;
            foreach (ServerPlayer other in scratch)
            {
                if (other.Hold != null && other.Hold.Target == p.Id) other.Hold = null;
            }
            Caught?.Invoke(p, report);
            AddNews(p, new ArrestNews { Kind = ArrestNewsKind.Arrested, Other = "", Report = report });
            ClearBribe(p);
            Log?.Invoke($"{p.Name} cayó en el rastrillaje (pierde la mochila: {report.LostValue}; conserva el equipo)");
            Radio?.Invoke($"Rastrillaje: cayó {p.Name}");
            Announce?.Invoke($"{p.Name} cayó en el rastrillaje.");
        }

        // ------------------------------------------------------------------ la coima (F3 parte D)

        /// <summary>Un pedido de una ventana: su saldo, una oferta de coima o la respuesta del policía.</summary>
        public BribeRefusal Request(ServerPlayer p, ArrestRequestKind kind, int amount, IEnumerable<ServerPlayer> players)
        {
            scratch.Clear();
            scratch.AddRange(players);
            Ensure(p);
            switch (kind)
            {
                case ArrestRequestKind.Balance:
                    if (TestBalance < 0) p.BankBalance = Math.Max(0, amount);
                    return BribeRefusal.None;
                case ArrestRequestKind.Offer:
                {
                    ServerPlayer officer = Find(p.DetainedBy);
                    BribeRefusal refusal = BribeRules.Check(Tuning, p.Custody.Detained && officer != null && officer.Duty.OnDuty,
                        p.BribeAmount > 0, p.BribeOffers, p.BribeLast, amount, p.BankBalance);
                    if (refusal != BribeRefusal.None)
                    {
                        Log?.Invoke($"{p.Name} quiso ofrecer {amount} de coima y no vale ({refusal})");
                        return refusal;
                    }
                    p.BribeAmount = amount;
                    p.BribeLeft = Tuning.BribeAnswerSeconds;
                    p.BribeOffers++;
                    AddNews(officer, new ArrestNews { Kind = ArrestNewsKind.BribeOffered, Other = p.Name, Amount = amount });
                    Log?.Invoke($"{p.Name} le ofrece {amount} de coima a {officer.Name}");
                    return BribeRefusal.None;
                }
                case ArrestRequestKind.Accept:
                case ArrestRequestKind.Reject:
                {
                    ServerPlayer robber = null;
                    foreach (ServerPlayer other in scratch)
                    {
                        if (other.BribeAmount > 0 && other.DetainedBy == p.Id && other.Custody != null && other.Custody.Detained) { robber = other; break; }
                    }
                    if (robber == null) return BribeRefusal.NotDetained;
                    Answer(robber, kind == ArrestRequestKind.Accept, false);
                    return BribeRefusal.None;
                }
                default:
                    return BribeRefusal.BadAmount;
            }
        }

        /// <summary>El policía contestó (o se le pasó el tiempo): acepta y lo suelta con todo, o sigue la entrega.</summary>
        private void Answer(ServerPlayer robber, bool accept, bool timeout)
        {
            ServerPlayer officer = Find(robber.DetainedBy);
            int amount = robber.BribeAmount;
            robber.BribeLast = amount;
            robber.BribeAmount = 0;
            robber.BribeLeft = 0f;
            if (!accept || officer == null || !officer.Duty.OnDuty || robber.BankBalance < amount)
            {
                AddNews(robber, new ArrestNews { Kind = ArrestNewsKind.BribeRejected, Other = officer?.Name ?? "", Amount = amount, Bonus = timeout });
                Log?.Invoke($"{officer?.Name ?? "nadie"} {(timeout ? "no contestó" : "rechazó")} la coima de {amount} de {robber.Name}");
                if (!timeout) Radio?.Invoke($"{officer?.Name} rechazó una coima de {robber.Name}");
                return;
            }
            robber.BankBalance -= amount;
            int taken = PoliceDeskSystem.Earn(officer.Duty, amount, Tuning);
            CustodySystem.Release(robber.Custody);
            robber.DetainedBy = 0;
            robber.DetainedOrdered = false;
            robber.OrderTimer = 0f;
            Bribes++;
            AddNews(robber, new ArrestNews { Kind = ArrestNewsKind.BribePaid, Other = officer.Name, Amount = amount });
            AddNews(officer, new ArrestNews { Kind = ArrestNewsKind.BribeTaken, Other = robber.Name, Amount = taken });
            Log?.Invoke($"{officer.Name} aceptó la coima de {amount} de {robber.Name} (le quedan {robber.BankBalance} en la cuenta; suma {taken} al turno)");
            ClearBribe(robber);
        }

        private static void ClearBribe(ServerPlayer p)
        {
            p.BribeAmount = 0;
            p.BribeLeft = 0f;
            p.BribeOffers = 0;
            p.BribeLast = 0;
        }

        /// <summary>Un jugador nuevo: el saldo de prueba, si lo hay.</summary>
        public void Joined(ServerPlayer p)
        {
            Ensure(p);
            if (TestBalance >= 0) p.BankBalance = TestBalance;
        }

        private static void AddNews(ServerPlayer p, ArrestNews news)
        {
            p.NewsCount++;
            news.Number = p.NewsCount;
            p.News.Add(news);
            while (p.News.Count > NewsKept) p.News.RemoveAt(0);
        }
    }
}
