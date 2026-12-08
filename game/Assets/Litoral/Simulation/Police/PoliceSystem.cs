using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// Policía IA (H2.6). Patrullas a pie que recorren las calles; atienden los avisos de golpe (el más cercano
    /// va corriendo y sale un refuerzo de la comisaría); si ven a un ladrón lo persiguen, piden refuerzos, lo
    /// buscan donde lo perdieron y, si lo alcanzan, lo esposan. Mueven a sus policías con las mismas reglas
    /// de movimiento que a un jugador.
    /// </summary>
    public static class PoliceSystem
    {
        private const float DoorReachedDistance = 1.2f;
        private const float StraightLineMax = 150f;

        /// <summary>Pone las patrullas iniciales en esquinas al azar (al empezar la partida).</summary>
        public static void Populate(PoliceForce force, PoliceWorld world, PoliceTuning tuning, int fameLevel)
        {
            int wanted = PatrolsFor(tuning, fameLevel);
            for (int i = 0; i < force.Officers.Length && i < wanted; i++)
            {
                int node = force.Random.Next(world.Streets.Count);
                StartPatrol(force, i, world.Streets.Nodes[node], node);
            }
        }

        /// <summary>
        /// Un golpe fue denunciado en <paramref name="position"/>. El aviso llega por radio después de un rato
        /// (más corto con más fama): ahí va la patrulla más cercana y sale un refuerzo de la comisaría.
        /// </summary>
        public static void Report(PoliceForce force, Vec3 position, PoliceWorld world, PoliceTuning tuning, float delayFactor,
            Vec3? blockade = null)
        {
            if (blockade.HasValue && tuning.BlockadeSeconds > 0f)
            {
                force.BlockadePoint = blockade.Value;
                force.BlockadeRequested = true;
            }
            force.IncidentOpen = true;
            force.IncidentReached = false;
            force.IncidentPosition = position;
            force.IncidentDelay = tuning.RadioDelaySeconds * (delayFactor > 0f ? delayFactor : 1f);
            force.RobberWanted = true;
            force.Eta = force.IncidentDelay + EstimateTravel(force, position, world, tuning);
        }

        /// <summary>
        /// Cerco (GDD 3.0): después de una denuncia, un policía sale a cortar el Paso un rato. Se escapa cruzando el
        /// Paso con vida (o vendiendo lo robado). Si ya hay cerco, se renueva el tiempo.
        /// </summary>
        public static void StartBlockade(PoliceForce force, Vec3 point, PoliceWorld world, PoliceTuning tuning)
        {
            force.BlockadePoint = point;
            force.BlockadeTimer = tuning.BlockadeSeconds;
            Vec3 toCity = force.Station - point;
            force.BlockadeYaw = Angles.HeadingOf(toCity.X, toCity.Z);
            foreach (PoliceOfficer officer in force.Officers) if (officer.Blockade && officer.OnDuty) return;
            int index = FreeOfficer(force);
            if (index >= 0)
            {
                StartPatrol(force, index, force.Station, world.Streets.Nearest(force.Station));
                force.Officers[index].Extra = true;
            }
            else
            {
                // Nadie libre: va el que patrulla más cerca del Paso.
                float best = float.PositiveInfinity;
                for (int i = 0; i < force.Officers.Length; i++)
                {
                    PoliceOfficer o = force.Officers[i];
                    if (o.Mode != OfficerMode.Patrol) continue;
                    float d = (o.Body.Position - point).HorizontalLength;
                    if (d < best)
                    {
                        best = d;
                        index = i;
                    }
                }
                if (index < 0) return;
            }
            PoliceOfficer chosen = force.Officers[index];
            chosen.Blockade = true;
            chosen.Mode = OfficerMode.Block;
            chosen.Goal = point;
            chosen.Path.Clear();
            force.Events.Add(new PoliceEvent(PoliceEventKind.Blocking, index));
        }

        private static void UpdateBlockade(PoliceForce force, PoliceWorld world, float deltaTime)
        {
            if (force.BlockadeTimer <= 0f) return;
            force.BlockadeTimer -= deltaTime;
            if (force.BlockadeTimer > 0f) return;
            force.BlockadeTimer = 0f;
            for (int i = 0; i < force.Officers.Length; i++)
            {
                PoliceOfficer officer = force.Officers[i];
                if (!officer.Blockade) continue;
                officer.Blockade = false;
                if (officer.Mode == OfficerMode.Block) EndHunt(force, i, world);
            }
            force.Events.Add(new PoliceEvent(PoliceEventKind.BlockadeOver));
        }

        /// <summary>Se terminó el golpe (escape o arresto) o el ladrón dejó de serlo: nadie lo busca por ese aviso.</summary>
        public static void CloseIncident(PoliceForce force)
        {
            force.IncidentOpen = false;
            force.RobberWanted = false;
        }

        public static void Tick(PoliceForce force, CharacterState robber, bool isRobber, PoliceWorld world,
            PoliceTuning tuning, MovementTuning officerTuning, IReadOnlyList<ICharacterCollision> bodies, int fameLevel,
            float deltaTime)
        {
            if (force == null) throw new ArgumentNullException(nameof(force));
            force.Events.Clear();
            if (!isRobber)
            {
                // Dejó de ser ladrón (salió de la Ciudad): nadie lo persigue y el aviso se cierra.
                force.RobberWanted = false;
                force.IncidentOpen = false;
                force.ArrestProgress = 0f;
            }

            KeepPatrolsOnTheStreet(force, world, tuning, fameLevel);
            if (force.BlockadeRequested)
            {
                force.BlockadeRequested = false;
                StartBlockade(force, force.BlockadePoint, world, tuning);
            }
            UpdateIncident(force, world, tuning, deltaTime);
            UpdateBlockade(force, world, deltaTime);

            bool wasHunting = force.Hunting;
            bool wasChasing = force.AnyChasing;
            for (int i = 0; i < force.Officers.Length; i++)
            {
                PoliceOfficer officer = force.Officers[i];
                if (!officer.OnDuty) continue;
                Think(force, i, robber, isRobber, world, tuning, deltaTime);
                CharacterInput order = Steer(officer, world, tuning, deltaTime, force.BlockadeYaw);
                CharacterMovementSystem.Tick(officer.Body, order, officerTuning, bodies[i], deltaTime);
                if (officer.Mode == OfficerMode.Return && Near(officer.Body.Position, force.Station, 2.5f))
                {
                    officer.Mode = OfficerMode.Off;
                    officer.Body.Velocity = Vec3.Zero;
                    force.Events.Add(new PoliceEvent(PoliceEventKind.OffDuty, i));
                }
            }

            UpdateArrest(force, robber, isRobber, tuning, deltaTime);

            bool chasing = force.AnyChasing;
            force.Hunting = false;
            foreach (PoliceOfficer officer in force.Officers)
            {
                if (officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Search) force.Hunting = true;
            }
            if (wasChasing && !chasing && force.Hunting) force.Events.Add(new PoliceEvent(PoliceEventKind.LostSight));
            if (wasHunting && !force.Hunting && !HasEvent(force, PoliceEventKind.Arrested))
            {
                force.Events.Add(new PoliceEvent(PoliceEventKind.GaveUp));
            }
        }

        public static int PatrolsFor(PoliceTuning tuning, int fameLevel)
        {
            int[] table = tuning.PatrolsByFame;
            if (table == null || table.Length == 0) return 1;
            int index = Math.Min(Math.Max(fameLevel, 1), table.Length) - 1;
            return table[index];
        }

        public static bool HasEvent(PoliceForce force, PoliceEventKind kind)
        {
            foreach (PoliceEvent e in force.Events)
            {
                if (e.Kind == kind) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ quién está en la calle

        private static void KeepPatrolsOnTheStreet(PoliceForce force, PoliceWorld world, PoliceTuning tuning, int fameLevel)
        {
            int wanted = PatrolsFor(tuning, fameLevel);
            int onStreet = 0;
            foreach (PoliceOfficer officer in force.Officers)
            {
                if (officer.OnDuty && officer.Mode != OfficerMode.Return && !officer.Extra && !officer.Blockade) onStreet++;
            }
            // Faltan: sale uno de la comisaría.
            if (onStreet < wanted)
            {
                int free = FreeOfficer(force);
                if (free >= 0) StartPatrol(force, free, force.Station, world.Streets.Nearest(force.Station));
            }
            // Sobran (bajó la fama): el que patrulla vuelve.
            else if (onStreet > wanted)
            {
                for (int i = force.Officers.Length - 1; i >= 0; i--)
                {
                    PoliceOfficer officer = force.Officers[i];
                    if (officer.Mode != OfficerMode.Patrol || officer.Extra) continue;
                    SendBack(officer);
                    break;
                }
            }
        }

        private static int FreeOfficer(PoliceForce force)
        {
            for (int i = 0; i < force.Officers.Length; i++)
            {
                if (!force.Officers[i].OnDuty) return i;
            }
            return -1;
        }

        private static void StartPatrol(PoliceForce force, int index, Vec3 position, int node)
        {
            PoliceOfficer officer = force.Officers[index];
            officer.Body.Position = position;
            officer.Body.Velocity = Vec3.Zero;
            officer.Body.FacingYaw = force.Random.Next(4) * 90f;
            officer.Mode = OfficerMode.Patrol;
            officer.Extra = false;
            officer.PreviousNode = -1;
            officer.NextNode = node;
            officer.Goal = position;
            officer.NoticeProgress = 0f;
            officer.Path.Clear();
            force.Events.Add(new PoliceEvent(PoliceEventKind.OnDuty, index));
        }

        private static void SendBack(PoliceOfficer officer)
        {
            officer.Mode = OfficerMode.Return;
            officer.Path.Clear();
        }

        // ------------------------------------------------------------------ avisos

        private static void UpdateIncident(PoliceForce force, PoliceWorld world, PoliceTuning tuning, float deltaTime)
        {
            if (!force.IncidentOpen) return;
            if (force.IncidentDelay > 0f)
            {
                force.IncidentDelay -= deltaTime;
                force.Eta = Math.Max(0f, force.Eta - deltaTime);
                if (force.IncidentDelay > 0f) return;
                Dispatch(force, world, tuning);
            }
            else if (!force.IncidentReached)
            {
                // Lo que le falta al más cercano que va en camino (por las calles, más o menos 1,3 veces la recta).
                float closest = float.PositiveInfinity;
                foreach (PoliceOfficer officer in force.Officers)
                {
                    if (officer.Mode != OfficerMode.Respond) continue;
                    closest = Math.Min(closest, (officer.Body.Position - force.IncidentPosition).HorizontalLength);
                }
                if (!float.IsPositiveInfinity(closest))
                {
                    force.Eta = Math.Max(0f, closest - tuning.ArrivalDistance) * 1.3f / Math.Max(tuning.SprintSpeed, 1f);
                }
                for (int i = 0; i < force.Officers.Length; i++)
                {
                    PoliceOfficer officer = force.Officers[i];
                    if (officer.Mode != OfficerMode.Respond) continue;
                    if (!Near(officer.Body.Position, force.IncidentPosition, tuning.ArrivalDistance)) continue;
                    force.IncidentReached = true;
                    force.Eta = 0f;
                    force.Events.Add(new PoliceEvent(PoliceEventKind.Arrived, i));
                    break;
                }
            }
        }

        /// <summary>El aviso llegó por radio: va la patrulla libre más cercana y sale un refuerzo de la comisaría.</summary>
        private static void Dispatch(PoliceForce force, PoliceWorld world, PoliceTuning tuning)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < force.Officers.Length; i++)
            {
                PoliceOfficer officer = force.Officers[i];
                if (officer.Mode != OfficerMode.Patrol && officer.Mode != OfficerMode.Return) continue;
                float distance = (officer.Body.Position - force.IncidentPosition).HorizontalLength;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            if (nearest >= 0) Respond(force, nearest, force.IncidentPosition);
            int backup = FreeOfficer(force);
            if (backup >= 0)
            {
                StartPatrol(force, backup, force.Station, world.Streets.Nearest(force.Station));
                force.Officers[backup].Extra = true;
                Respond(force, backup, force.IncidentPosition);
            }
            force.Eta = EstimateTravel(force, force.IncidentPosition, world, tuning);
        }

        private static void Respond(PoliceForce force, int index, Vec3 where)
        {
            PoliceOfficer officer = force.Officers[index];
            officer.Mode = OfficerMode.Respond;
            officer.Goal = where;
            officer.Path.Clear();
            force.Events.Add(new PoliceEvent(PoliceEventKind.Responding, index));
        }

        /// <summary>Cuánto tardaría en llegar el policía más cercano (en la calle, o saliendo de la comisaría).</summary>
        private static float EstimateTravel(PoliceForce force, Vec3 where, PoliceWorld world, PoliceTuning tuning)
        {
            float speed = Math.Max(tuning.SprintSpeed, 1f);
            float best = Distance(world, force.Station, where);
            foreach (PoliceOfficer officer in force.Officers)
            {
                if (officer.Mode != OfficerMode.Patrol && officer.Mode != OfficerMode.Respond) continue;
                best = Math.Min(best, Distance(world, officer.Body.Position, where));
            }
            return best / speed;
        }

        private static float Distance(PoliceWorld world, Vec3 from, Vec3 to)
        {
            StreetGraph streets = world.Streets;
            if (streets.Count == 0) return (to - from).HorizontalLength;
            int a = streets.Nearest(from);
            int b = streets.Nearest(to);
            List<int> path = streets.Path(a, b);
            if (path.Count == 0) return (to - from).HorizontalLength;
            return (streets.Nodes[a] - from).HorizontalLength + streets.Length(path) + (to - streets.Nodes[b]).HorizontalLength;
        }

        // ------------------------------------------------------------------ cabeza de cada policía

        private static void Think(PoliceForce force, int index, CharacterState robber, bool isRobber, PoliceWorld world,
            PoliceTuning tuning, float deltaTime)
        {
            PoliceOfficer officer = force.Officers[index];
            bool target = isRobber && (tuning.ChaseAnyRobber || force.RobberWanted);
            bool alert = officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Respond || officer.Mode == OfficerMode.Search
                || officer.Mode == OfficerMode.Block;
            // El del cerco está atento a todo lo que se acerca al Paso (se lo esquiva agachado o sin línea de vista).
            officer.SeesRobber = target && Sees(officer, robber, world, tuning,
                wideOpen: officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Block);

            if (officer.SeesRobber)
            {
                officer.LastSeen = robber.Position;
                officer.LostTimer = 0f;
                if (officer.Mode != OfficerMode.Chase)
                {
                    // Una patrulla tranquila tarda un momento en darse cuenta; una alerta, no.
                    officer.NoticeProgress += deltaTime;
                    if (alert || force.RobberHelpless || officer.NoticeProgress >= tuning.NoticeSeconds) StartChase(force, index, world, tuning);
                }
            }
            else
            {
                officer.NoticeProgress = Math.Max(0f, officer.NoticeProgress - deltaTime);
            }

            if (!isRobber && (officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Search || officer.Mode == OfficerMode.Respond))
            {
                EndHunt(force, index, world);
                return;
            }

            switch (officer.Mode)
            {
                case OfficerMode.Patrol:
                    PatrolStep(force, officer, world, tuning);
                    break;
                case OfficerMode.Respond:
                    officer.Goal = force.IncidentOpen ? force.IncidentPosition : officer.Goal;
                    if (Near(officer.Body.Position, officer.Goal, tuning.ArrivalDistance * 0.5f) || (!force.IncidentOpen && Near(officer.Body.Position, officer.Goal, tuning.ArrivalDistance)))
                    {
                        // Llegó y no lo ve: revisa la zona.
                        StartSearch(officer, officer.Goal, tuning);
                    }
                    break;
                case OfficerMode.Chase:
                    officer.Goal = officer.LastSeen;
                    if (!officer.SeesRobber)
                    {
                        officer.LostTimer += deltaTime;
                        if (officer.LostTimer >= tuning.LoseSightSeconds) StartSearch(officer, officer.LastSeen, tuning);
                    }
                    break;
                case OfficerMode.Search:
                    officer.SearchTimer -= deltaTime;
                    if (!officer.ReachedSearchPoint && Near(officer.Body.Position, officer.Goal, 2.5f)) officer.ReachedSearchPoint = true;
                    if (officer.SearchTimer <= 0f) EndHunt(force, index, world);
                    break;
                case OfficerMode.Return:
                    officer.Goal = force.Station;
                    break;
                case OfficerMode.Block:
                    officer.Goal = force.BlockadePoint;
                    break;
            }
        }

        private static bool Sees(PoliceOfficer officer, CharacterState robber, PoliceWorld world, PoliceTuning tuning, bool wideOpen)
        {
            Vec3 to = robber.Position - officer.Body.Position;
            float distance = to.HorizontalLength;
            float range = tuning.ViewDistance * (robber.Stance == Stance.Crouching ? tuning.CrouchViewFactor : 1f);
            if (distance > range || Math.Abs(to.Y) > 6f) return false;
            if (!wideOpen && distance > tuning.NoticeDistance)
            {
                float heading = Angles.HeadingOf(to.X, to.Z);
                if (Math.Abs(Angles.Delta(officer.Body.FacingYaw, heading)) > tuning.ViewHalfAngle) return false;
            }
            Vec3 eye = officer.Body.Position.WithY(officer.Body.Position.Y + tuning.EyeHeight);
            float chest = robber.Stance == Stance.Crouching ? 0.8f : 1.3f;
            return world.Sight.IsClear(eye, robber.Position.WithY(robber.Position.Y + chest));
        }

        private static void StartChase(PoliceForce force, int index, PoliceWorld world, PoliceTuning tuning)
        {
            PoliceOfficer chaser = force.Officers[index];
            chaser.Mode = OfficerMode.Chase;
            chaser.Goal = chaser.LastSeen;
            chaser.Path.Clear();
            force.Events.Add(new PoliceEvent(PoliceEventKind.Spotted, index));
            // Pide refuerzos por radio: las patrullas cercanas van al lugar.
            for (int i = 0; i < force.Officers.Length; i++)
            {
                PoliceOfficer other = force.Officers[i];
                if (other.Mode != OfficerMode.Patrol) continue;
                if (!Near(other.Body.Position, chaser.LastSeen, tuning.BackupDistance)) continue;
                Respond(force, i, chaser.LastSeen);
            }
        }

        private static void StartSearch(PoliceOfficer officer, Vec3 where, PoliceTuning tuning)
        {
            officer.Mode = OfficerMode.Search;
            officer.Goal = where;
            officer.SearchTimer = tuning.SearchSeconds;
            officer.ReachedSearchPoint = false;
            officer.Path.Clear();
        }

        private static void EndHunt(PoliceForce force, int index, PoliceWorld world)
        {
            PoliceOfficer officer = force.Officers[index];
            officer.NoticeProgress = 0f;
            officer.Path.Clear();
            if (officer.Blockade && force.BlockadeActive)
            {
                // Lo perdió: vuelve a cortar el Paso mientras dure el cerco.
                officer.Mode = OfficerMode.Block;
                officer.Goal = force.BlockadePoint;
                return;
            }
            officer.Blockade = false;
            if (officer.Extra)
            {
                SendBack(officer);
                return;
            }
            officer.Mode = OfficerMode.Patrol;
            officer.PreviousNode = -1;
            officer.NextNode = world == null ? -1 : world.Streets.Nearest(officer.Body.Position, world.Sight);
        }

        private static void PatrolStep(PoliceForce force, PoliceOfficer officer, PoliceWorld world, PoliceTuning tuning)
        {
            StreetGraph streets = world.Streets;
            if (officer.NextNode < 0) officer.NextNode = streets.Nearest(officer.Body.Position, world.Sight);
            Vec3 corner = streets.Nodes[officer.NextNode];
            if (Near(officer.Body.Position, corner, tuning.NodeReachedDistance))
            {
                // En la esquina elige una calle al azar, sin volver por donde vino (salvo que no haya otra).
                IReadOnlyList<int> options = streets.Neighbors(officer.NextNode);
                int pick = -1;
                if (options.Count > 0)
                {
                    int count = 0;
                    foreach (int n in options) if (n != officer.PreviousNode) count++;
                    if (count == 0) pick = options[0];
                    else
                    {
                        int k = force.Random.Next(count);
                        foreach (int n in options)
                        {
                            if (n == officer.PreviousNode) continue;
                            if (k-- == 0)
                            {
                                pick = n;
                                break;
                            }
                        }
                    }
                }
                officer.PreviousNode = officer.NextNode;
                officer.NextNode = pick >= 0 ? pick : officer.NextNode;
                corner = streets.Nodes[officer.NextNode];
            }
            officer.Goal = corner;
        }

        // ------------------------------------------------------------------ arresto

        private static void UpdateArrest(PoliceForce force, CharacterState robber, bool isRobber, PoliceTuning tuning, float deltaTime)
        {
            bool close = false;
            if (isRobber)
            {
                foreach (PoliceOfficer officer in force.Officers)
                {
                    if (officer.Mode != OfficerMode.Chase) continue;
                    Vec3 gap = robber.Position - officer.Body.Position;
                    if (gap.HorizontalLength <= tuning.ArrestDistance && Math.Abs(gap.Y) < 1.5f)
                    {
                        close = true;
                        break;
                    }
                }
            }
            force.ArrestProgress = close ? force.ArrestProgress + deltaTime : 0f;
            if (force.ArrestProgress < tuning.ArrestSeconds) return;
            force.ArrestProgress = 0f;
            force.Events.Add(new PoliceEvent(PoliceEventKind.Arrested));
            force.IncidentOpen = false;
            force.RobberWanted = false;
            for (int i = 0; i < force.Officers.Length; i++)
            {
                OfficerMode mode = force.Officers[i].Mode;
                if (mode == OfficerMode.Chase || mode == OfficerMode.Search || mode == OfficerMode.Respond) EndHunt(force, i, null);
            }
        }

        // ------------------------------------------------------------------ cómo se mueve

        private static CharacterInput Steer(PoliceOfficer officer, PoliceWorld world, PoliceTuning tuning, float deltaTime, float blockadeYaw = 0f)
        {
            CharacterState body = officer.Body;
            bool run = officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Respond ||
                       (officer.Mode == OfficerMode.Search && !officer.ReachedSearchPoint);

            // Cortando el Paso: parado, mirando hacia la Ciudad.
            if (officer.Mode == OfficerMode.Block && Near(body.Position, officer.Goal, 1.5f))
            {
                return new CharacterInput { LookYaw = blockadeYaw };
            }
            if (officer.Mode == OfficerMode.Block) run = true;

            // Buscando en el lugar: mira alrededor.
            if (officer.Mode == OfficerMode.Search && officer.ReachedSearchPoint)
            {
                return new CharacterInput { LookYaw = body.FacingYaw + 120f * deltaTime };
            }

            Vec3 goal = officer.Goal;
            Vec3 target = goal;
            bool viaDoor = false;
            foreach (PoliceBuilding building in world.Buildings)
            {
                bool goalInside = building.IsInside(goal);
                bool officerInside = building.IsInside(body.Position);
                if (goalInside == officerInside) continue;
                if (officerInside) target = building.DoorOutside;
                else if (Near(body.Position, building.DoorOutside, DoorReachedDistance)) target = building.DoorInside;
                else
                {
                    // Hasta la puerta va por las calles, como a cualquier otro lado.
                    target = building.DoorOutside;
                    break;
                }
                viaDoor = true;
                break;
            }

            if (!viaDoor && (officer.ForcePathTimer > 0f || !CanGoStraight(body.Position, target, world, tuning)))
            {
                target = NextPathPoint(officer, target, world, tuning);
            }
            else
            {
                officer.Path.Clear();
            }

            Vec3 to = (target - body.Position).Horizontal;
            if (to.HorizontalLength < 0.3f) return new CharacterInput { LookYaw = body.FacingYaw };
            var input = new CharacterInput
            {
                LookYaw = Angles.HeadingOf(to.X, to.Z),
                MoveForward = 1f,
                Sprint = run,
                Walk = !run,
            };

            // Si se trabó contra algo, da un paso al costado.
            // Se mide si avanza de verdad: resbalar contra un poste también da velocidad.
            if ((body.Position - officer.StuckAnchor).HorizontalLength > 1f)
            {
                officer.StuckAnchor = body.Position;
                officer.StuckTimer = 0f;
            }
            else officer.StuckTimer += deltaTime;
            if (officer.ForcePathTimer > 0f) officer.ForcePathTimer -= deltaTime;
            if (officer.StuckTimer > 1.2f)
            {
                // Trabado: un paso al costado (alternando el lado) y un rato por las calles, sin cortar camino.
                officer.StuckTimer = 0f;
                officer.SidestepTimer = 0.8f;
                officer.SidestepSide = -officer.SidestepSide;
                officer.ForcePathTimer = 4f;
                officer.Path.Clear();
            }
            if (officer.SidestepTimer > 0f)
            {
                officer.SidestepTimer -= deltaTime;
                input.MoveRight = officer.SidestepSide;
                input.MoveForward = 0.3f;
            }
            return input;
        }

        private static bool CanGoStraight(Vec3 from, Vec3 to, PoliceWorld world, PoliceTuning tuning)
        {
            if ((to - from).HorizontalLength > StraightLineMax) return false;
            return world.Sight.IsWalkable(from, to);
        }

        private static Vec3 NextPathPoint(PoliceOfficer officer, Vec3 goal, PoliceWorld world, PoliceTuning tuning)
        {
            StreetGraph streets = world.Streets;
            if (streets.Count == 0) return goal;
            bool replan = officer.Path.Count == 0 || (officer.PathGoal - goal).HorizontalLength > 6f;
            if (replan)
            {
                int from = streets.Nearest(officer.Body.Position, world.Sight, tuning.EyeHeight);
                int to = streets.Nearest(goal, world.Sight, tuning.EyeHeight);
                officer.Path.Clear();
                officer.Path.AddRange(streets.Path(from, to));
                officer.PathIndex = 0;
                officer.PathGoal = goal;
                if (officer.Path.Count == 0) return goal;
            }
            while (officer.PathIndex < officer.Path.Count)
            {
                Vec3 corner = streets.Nodes[officer.Path[officer.PathIndex]];
                if (!Near(officer.Body.Position, corner, tuning.NodeReachedDistance))
                {
                    // Si ya se llega derecho a la esquina siguiente, no hace falta pasar por esta.
                    if (officer.PathIndex + 1 < officer.Path.Count && officer.ForcePathTimer <= 0f &&
                        world.Sight.IsWalkable(officer.Body.Position, streets.Nodes[officer.Path[officer.PathIndex + 1]]))
                    {
                        officer.PathIndex++;
                        continue;
                    }
                    return corner;
                }
                officer.PathIndex++;
            }
            // Recorrió el camino: de la última esquina, derecho al objetivo.
            return goal;
        }

        private static bool Near(Vec3 a, Vec3 b, float distance) => (a - b).HorizontalLength <= distance;
    }
}
