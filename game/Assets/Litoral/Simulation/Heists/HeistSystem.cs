using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Reglas de un golpe chico (GDD §5), un tick a la vez.
    /// - Panel de alarma afuera: manipularlo (lento) la anula; romperlo (rápido) también, pero un vecino avisa.
    /// - Puerta de servicio: forzarla (rápido) dispara la cuenta regresiva de la alarma; la ganzúa es lenta y silenciosa.
    /// - La puerta de adelante está abierta (el local atiende): entrar por ahí no dispara la alarma, pero te ven.
    /// - Empleados: el que es apuntado levanta las manos; si no se lo controla a tiempo, aprieta el botón de pánico.
    /// - Clientes: al piso, o salen corriendo a avisar (si se les apunta antes de salir, se tiran al piso).
    /// - Muebles: caja, vitrinas (romper el vidrio dispara la alarma; forzar la cerradura no), gabinetes y caja
    ///   fuerte (pide la llave, que tiene el encargado: hay que apuntarle y pedírsela).
    /// - Menú chico junto al objeto con 1 a 3 acciones; cada acción se mantiene (Iniciar → Completar / Cancelar).
    /// - La policía llega cuando alguien avisa; el ladrón se escapa alejándose o lo arrestan y pierde lo que lleva.
    /// Solo el ladrón puede robar.
    /// </summary>
    public static class HeistSystem
    {
        public static void Tick(HeistState state, CharacterState thief, bool isRobber, in HeistInput input, LootBag bag,
            HeistTuning tuning, ShopLayout layout, MovementTuning officerTuning, ICharacterCollision officerCollision,
            float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (thief == null) throw new ArgumentNullException(nameof(thief));
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            state.Events.Clear();

            if (state.Outcome != HeistOutcome.InProgress)
            {
                state.Menu.Clear();
                UpdateReopen(state, thief, layout, deltaTime);
                return;
            }

            UpdateThief(state, thief, isRobber, layout);
            UpdateEmployees(state, thief, isRobber, tuning, layout, deltaTime);
            UpdateCustomers(state, thief, isRobber, tuning, layout, deltaTime);
            BuildMenu(state, thief, isRobber, tuning, layout);
            UpdateAction(state, thief, input, bag, tuning, layout, deltaTime);
            UpdateAlarm(state, tuning, deltaTime);
            UpdatePolice(state, thief, layout, officerTuning, officerCollision, tuning, deltaTime);
            UpdateOutcome(state, thief, bag, tuning, layout, deltaTime);
        }

        // ------------------------------------------------------------------ ladrón y personas

        private static void UpdateThief(HeistState state, CharacterState thief, bool isRobber, ShopLayout layout)
        {
            state.ThiefRoom = layout.RoomOf(thief.Position);
            if (state.ThiefInside && isRobber && !state.Started)
            {
                state.Started = true;
                state.Events.Add(HeistEvent.HeistStarted);
            }
        }

        private static void UpdateEmployees(HeistState state, CharacterState thief, bool isRobber, HeistTuning tuning,
            ShopLayout layout, float deltaTime)
        {
            for (int i = 0; i < state.Employees.Length; i++)
            {
                EmployeeRuntime employee = state.Employees[i];
                EmployeeSpec spec = layout.Employees[i];
                if (employee.State == EmployeeState.HandsUp) continue;
                if (!isRobber || state.ThiefRoom != spec.Room) continue;

                if (thief.Aiming && IsAimedAt(thief, spec.Position, tuning))
                {
                    employee.State = EmployeeState.HandsUp;
                    state.Events.Add(HeistEvent.EmployeeHandsUp);
                    continue;
                }

                if (employee.PressedPanic) continue;
                employee.Exposure += deltaTime;
                if (employee.Exposure < tuning.EmployeeReactionSeconds) continue;
                employee.State = EmployeeState.Alerted;
                employee.PressedPanic = true;
                state.Events.Add(HeistEvent.EmployeeAlerted);
                Dispatch(state, tuning);
            }
        }

        private static void UpdateCustomers(HeistState state, CharacterState thief, bool isRobber, HeistTuning tuning,
            ShopLayout layout, float deltaTime)
        {
            for (int i = 0; i < state.Customers.Length; i++)
            {
                CustomerRuntime customer = state.Customers[i];
                CustomerSpec spec = layout.Customers[i];
                CharacterState body = customer.Body;
                body.Velocity = Vec3.Zero;
                switch (customer.State)
                {
                    case CustomerState.Browsing:
                        if (!isRobber || state.ThiefRoom != spec.Room) break;
                        if (spec.Flees)
                        {
                            customer.State = CustomerState.Fleeing;
                            customer.Waypoint = 0;
                            state.Events.Add(HeistEvent.CustomerFled);
                        }
                        else
                        {
                            GetDown(customer);
                            state.Events.Add(HeistEvent.CustomerDown);
                        }
                        break;

                    case CustomerState.Fleeing:
                        if (isRobber && thief.Aiming && state.ThiefInside && layout.IsInside(body.Position)
                            && IsAimedAt(thief, body.Position, tuning))
                        {
                            GetDown(customer);
                            state.Events.Add(HeistEvent.CustomerStopped);
                            break;
                        }
                        customer.Scared += deltaTime;
                        if (customer.Scared < tuning.CustomerFreezeSeconds) break;
                        if (RunAlong(body, FleePath(layout), ref customer.Waypoint, tuning.CustomerFleeSpeed, deltaTime))
                        {
                            customer.State = CustomerState.Gone;
                            state.Events.Add(HeistEvent.CustomerEscaped);
                            Dispatch(state, tuning);
                        }
                        break;
                }
            }
        }

        private static void GetDown(CustomerRuntime customer)
        {
            customer.State = CustomerState.Down;
            customer.Body.Stance = Stance.Crouching;
            customer.Body.Velocity = Vec3.Zero;
        }

        private static Vec3[] FleePath(ShopLayout layout) =>
            new[] { layout.FrontDoorInside, layout.FrontDoorOutside, layout.FleePoint };

        /// <summary>Mueve el cuerpo por los puntos del camino; devuelve true al llegar al último.</summary>
        private static bool RunAlong(CharacterState body, Vec3[] path, ref int waypoint, float speed, float deltaTime)
        {
            float step = speed * deltaTime;
            while (waypoint < path.Length)
            {
                Vec3 target = path[waypoint].WithY(body.Position.Y);
                Vec3 to = target - body.Position;
                float distance = to.HorizontalLength;
                if (distance > step)
                {
                    Vec3 direction = to * (1f / distance);
                    body.Position += direction * step;
                    body.Velocity = direction * speed;
                    body.FacingYaw = Angles.HeadingOf(direction.X, direction.Z);
                    return false;
                }
                body.Position = target;
                step -= distance;
                waypoint++;
            }
            body.Velocity = Vec3.Zero;
            return true;
        }

        /// <summary>El ladrón apunta hacia el punto, cerca y dentro de un cono.</summary>
        public static bool IsAimedAt(CharacterState thief, Vec3 target, HeistTuning tuning)
        {
            Vec3 to = (target - thief.Position).Horizontal;
            float distance = to.HorizontalLength;
            if (distance > tuning.AimControlDistance) return false;
            if (distance < 0.01f) return true;
            float heading = Angles.HeadingOf(to.X, to.Z);
            return MathF.Abs(Angles.Delta(thief.FacingYaw, heading)) <= tuning.AimControlConeDegrees;
        }

        // ------------------------------------------------------------------ menú y acciones

        private static void BuildMenu(HeistState state, CharacterState thief, bool isRobber, HeistTuning tuning,
            ShopLayout layout)
        {
            HeistMenu menu = state.Menu;
            menu.Clear();
            float best = float.MaxValue;

            void Consider(HeistSpotKind kind, int index, Vec3 point, Vec3 anchor, float reach)
            {
                float distance = (thief.Position - point).HorizontalLength;
                if (distance > reach || MathF.Abs(thief.Position.Y - point.Y) > 1.2f || distance >= best) return;
                best = distance;
                menu.Kind = kind;
                menu.Index = index;
                menu.Anchor = anchor;
            }

            if (!state.ThiefInside)
            {
                if (state.Alarm == AlarmState.Armed || state.Alarm == AlarmState.Countdown)
                {
                    Consider(HeistSpotKind.AlarmPanel, -1, layout.Panel, layout.Panel, tuning.InteractDistance);
                }
                if (state.ServiceDoor == DoorState.Locked)
                {
                    Consider(HeistSpotKind.ServiceDoorOutside, -1, layout.ServiceDoorOutside, layout.ServiceDoorOutside,
                        tuning.InteractDistance);
                }
            }
            else
            {
                if (state.ServiceDoor == DoorState.Locked)
                {
                    Consider(HeistSpotKind.ServiceDoorInside, -1, layout.ServiceDoorInside, layout.ServiceDoorInside,
                        tuning.InteractDistance);
                }
                for (int i = 0; i < layout.Fixtures.Count; i++)
                {
                    if (state.Fixtures[i].Opened) continue;
                    FixtureSpec fixture = layout.Fixtures[i];
                    Consider(fixture.Kind, i, fixture.Position, fixture.Position, tuning.InteractDistance);
                }
                for (int i = 0; i < layout.Employees.Count; i++)
                {
                    EmployeeSpec spec = layout.Employees[i];
                    if (!spec.HasKey || state.Employees[i].GaveKey || state.ThiefRoom != spec.Room) continue;
                    Consider(HeistSpotKind.Employee, i, spec.Position, spec.Position, tuning.KeyAskDistance);
                }
            }

            if (menu.IsEmpty) return;
            BlockReason robber = isRobber ? BlockReason.None : BlockReason.NotRobber;
            switch (menu.Kind)
            {
                case HeistSpotKind.AlarmPanel:
                    menu.Options.Add(new HeistOption(HeistAction.TamperPanel, robber));
                    menu.Options.Add(new HeistOption(HeistAction.SmashPanel, robber));
                    break;
                case HeistSpotKind.ServiceDoorOutside:
                    menu.Options.Add(new HeistOption(HeistAction.ForceDoor, robber));
                    menu.Options.Add(new HeistOption(HeistAction.PickDoor, robber));
                    break;
                case HeistSpotKind.ServiceDoorInside:
                    menu.Options.Add(new HeistOption(HeistAction.OpenDoor, robber));
                    break;
                case HeistSpotKind.Register:
                    menu.Options.Add(new HeistOption(HeistAction.OpenRegister, robber));
                    break;
                case HeistSpotKind.DisplayCase:
                    menu.Options.Add(new HeistOption(HeistAction.SmashCase, robber));
                    menu.Options.Add(new HeistOption(HeistAction.PickCase, robber));
                    break;
                case HeistSpotKind.Cabinet:
                    menu.Options.Add(new HeistOption(HeistAction.SearchCabinet, robber));
                    break;
                case HeistSpotKind.Safe:
                    menu.Options.Add(new HeistOption(HeistAction.OpenSafeWithKey,
                        robber != BlockReason.None ? robber : state.HasKey ? BlockReason.None : BlockReason.NeedsKey));
                    menu.Options.Add(new HeistOption(HeistAction.DrillSafe,
                        robber != BlockReason.None ? robber : BlockReason.NeedsTool));
                    break;
                case HeistSpotKind.Employee:
                    bool controlled = state.Employees[menu.Index].State == EmployeeState.HandsUp;
                    menu.Options.Add(new HeistOption(HeistAction.AskForKey,
                        robber != BlockReason.None ? robber : controlled ? BlockReason.None : BlockReason.NotControlled));
                    break;
            }
        }

        private static void UpdateAction(HeistState state, CharacterState thief, in HeistInput input, LootBag bag,
            HeistTuning tuning, ShopLayout layout, float deltaTime)
        {
            HeistMenu menu = state.Menu;
            int held = input.HeldOption;
            if (held < 0) state.WaitRelease = false;
            bool hasOption = held >= 0 && held < menu.Options.Count;
            HeistOption option = hasOption ? menu.Options[held] : default;
            bool still = thief.HorizontalSpeed <= tuning.CancelSpeed;

            if (state.Active != null)
            {
                bool keep = hasOption && option.Enabled && still && option.Action == state.ActiveAction
                    && menu.SameTarget(state.ActiveKind, state.ActiveIndex);
                if (!keep)
                {
                    state.Active = null;
                    state.Events.Add(HeistEvent.ActionCancelled);
                    return;
                }
            }
            else
            {
                if (!hasOption || !option.Enabled || !still || state.WaitRelease) return;
                state.Active = new HoldAction(tuning.Duration(option.Action));
                state.ActiveAction = option.Action;
                state.ActiveKind = menu.Kind;
                state.ActiveIndex = menu.Index;
                state.Events.Add(HeistEvent.ActionStarted);
            }

            if (state.Active.Tick(true, true, deltaTime) != HoldResult.Completed) return;
            state.Active = null;
            state.WaitRelease = true;
            state.Started = true;
            Complete(state, state.ActiveAction, state.ActiveIndex, bag, tuning, layout);
        }

        private static void Complete(HeistState state, HeistAction action, int index, LootBag bag, HeistTuning tuning,
            ShopLayout layout)
        {
            switch (action)
            {
                case HeistAction.TamperPanel:
                    state.Alarm = AlarmState.Disabled;
                    state.AlarmCountdown = 0f;
                    state.Events.Add(HeistEvent.PanelTampered);
                    break;
                case HeistAction.SmashPanel:
                    state.Alarm = AlarmState.Disabled;
                    state.AlarmCountdown = 0f;
                    state.NeighborCallPending = true;
                    state.NeighborCallTimer = tuning.NeighborCallSeconds;
                    state.Events.Add(HeistEvent.PanelSmashed);
                    break;
                case HeistAction.ForceDoor:
                    state.ServiceDoor = DoorState.Open;
                    state.Events.Add(HeistEvent.DoorForced);
                    TripAlarm(state, tuning);
                    break;
                case HeistAction.PickDoor:
                    state.ServiceDoor = DoorState.Open;
                    state.Events.Add(HeistEvent.DoorPicked);
                    break;
                case HeistAction.OpenDoor:
                    state.ServiceDoor = DoorState.Open;
                    state.Events.Add(HeistEvent.DoorOpened);
                    break;
                case HeistAction.SmashCase:
                    state.Fixtures[index].Smashed = true;
                    state.Events.Add(HeistEvent.CaseSmashed);
                    TripAlarm(state, tuning);
                    TakeLoot(state, index, bag, layout);
                    break;
                case HeistAction.OpenRegister:
                case HeistAction.PickCase:
                case HeistAction.SearchCabinet:
                case HeistAction.OpenSafeWithKey:
                    TakeLoot(state, index, bag, layout);
                    break;
                case HeistAction.AskForKey:
                    state.Employees[index].GaveKey = true;
                    state.HasKey = true;
                    state.Events.Add(HeistEvent.KeyObtained);
                    break;
            }
        }

        private static void TakeLoot(HeistState state, int fixture, LootBag bag, ShopLayout layout)
        {
            state.Fixtures[fixture].Opened = true;
            LootContents loot = layout.Fixtures[fixture].Loot;
            bag.Add(loot);
            state.TakenValue += loot.TotalValue;
            state.LastLoot = loot;
            state.LastLootFixture = fixture;
            state.Events.Add(HeistEvent.LootTaken);
        }

        // ------------------------------------------------------------------ alarma y policía

        private static void TripAlarm(HeistState state, HeistTuning tuning)
        {
            if (state.Alarm != AlarmState.Armed) return;
            state.Alarm = AlarmState.Countdown;
            state.AlarmCountdown = tuning.AlarmCountdownSeconds;
            state.Events.Add(HeistEvent.AlarmCountdownStarted);
        }

        private static void UpdateAlarm(HeistState state, HeistTuning tuning, float deltaTime)
        {
            if (state.NeighborCallPending)
            {
                state.NeighborCallTimer -= deltaTime;
                if (state.NeighborCallTimer <= 0f)
                {
                    state.NeighborCallPending = false;
                    state.NeighborCallTimer = 0f;
                    state.Events.Add(HeistEvent.NeighborCalled);
                    Dispatch(state, tuning);
                }
            }

            if (state.Alarm != AlarmState.Countdown) return;
            state.AlarmCountdown -= deltaTime;
            if (state.AlarmCountdown > 0f) return;
            state.AlarmCountdown = 0f;
            state.Alarm = AlarmState.Ringing;
            state.Events.Add(HeistEvent.AlarmRinging);
            Dispatch(state, tuning);
        }

        private static void Dispatch(HeistState state, HeistTuning tuning)
        {
            if (state.Police != PoliceState.None) return;
            state.Police = PoliceState.Dispatched;
            state.PoliceEta = tuning.PoliceResponseSeconds;
            state.Events.Add(HeistEvent.PoliceDispatched);
        }

        private static void UpdatePolice(HeistState state, CharacterState thief, ShopLayout layout,
            MovementTuning officerTuning, ICharacterCollision officerCollision, HeistTuning tuning, float deltaTime)
        {
            if (state.Police == PoliceState.Dispatched)
            {
                state.PoliceEta -= deltaTime;
                if (state.PoliceEta > 0f) return;
                state.PoliceEta = 0f;
                state.Police = PoliceState.OnScene;
                Vec3 toDoor = layout.FrontDoorOutside - layout.PoliceSpawn;
                state.Officer = new CharacterState
                {
                    Position = layout.PoliceSpawn,
                    FacingYaw = Angles.HeadingOf(toDoor.X, toDoor.Z),
                };
                state.Events.Add(HeistEvent.PoliceArrived);
            }

            if (state.Police != PoliceState.OnScene) return;
            CharacterInput order = PoliceBrain.Think(state.Officer, thief, layout.IsInside, layout.FrontDoorOutside);
            CharacterMovementSystem.Tick(state.Officer, order, officerTuning, officerCollision, deltaTime);
        }

        private static void UpdateOutcome(HeistState state, CharacterState thief, LootBag bag, HeistTuning tuning,
            ShopLayout layout, float deltaTime)
        {
            if (state.Officer != null)
            {
                Vec3 gap = thief.Position - state.Officer.Position;
                bool close = gap.HorizontalLength <= tuning.ArrestDistance && MathF.Abs(gap.Y) < 1.5f;
                state.ArrestProgress = close ? state.ArrestProgress + deltaTime : 0f;
                if (state.ArrestProgress >= tuning.ArrestSeconds)
                {
                    Finish(state, HeistOutcome.Arrested, tuning);
                    state.LostValue = bag.Clear();
                    state.Events.Add(HeistEvent.Arrested);
                    return;
                }
            }

            if (!state.Started || state.ThiefInside) return;
            bool farFromShop = (thief.Position - layout.FrontDoorOutside).HorizontalLength >= tuning.EscapeDistance;
            bool lostThePolice = state.Officer == null
                || (thief.Position - state.Officer.Position).HorizontalLength >= tuning.LoseDistance;
            if (farFromShop && lostThePolice)
            {
                Finish(state, HeistOutcome.Escaped, tuning);
                state.Events.Add(HeistEvent.Escaped);
            }
        }

        private static void Finish(HeistState state, HeistOutcome outcome, HeistTuning tuning)
        {
            state.Outcome = outcome;
            state.Active = null;
            state.Menu.Clear();
            state.ReopenTimer = tuning.ReopenSeconds;
            if (state.Officer != null) state.Officer.Velocity = Vec3.Zero;
        }

        private static void UpdateReopen(HeistState state, CharacterState thief, ShopLayout layout, float deltaTime)
        {
            if (state.ReadyToReopen || layout.IsInside(thief.Position)) return;
            state.ReopenTimer -= deltaTime;
            if (state.ReopenTimer > 0f) return;
            state.ReadyToReopen = true;
            state.Events.Add(HeistEvent.ShopReopened);
        }
    }
}
