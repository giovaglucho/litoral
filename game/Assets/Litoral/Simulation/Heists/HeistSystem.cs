using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Heists
{
    /// <summary>
    /// Reglas de un golpe chico (GDD §5), un tick a la vez.
    /// - Panel de alarma afuera: manipularlo (lento) la anula; romperlo (rápido) también, pero un vecino avisa.
    /// - Puerta de servicio y caja registradora: romperlas dispara la cuenta regresiva de la alarma; con ganzúa (objeto de la
    ///   mochila, de un solo uso) es silencioso y tarda lo mismo (como en el género). Sin ganzúa, solo romper.
    /// - La puerta de adelante está abierta (el local atiende): entrar por ahí no dispara la alarma, pero te ven.
    /// - Empleados: el que es apuntado levanta las manos; si no se lo controla a tiempo, aprieta el botón de pánico.
    /// - Clientes: al piso, o salen corriendo a avisar (si se les apunta antes de salir, se tiran al piso).
    /// - Muebles: caja, vitrinas (solo se rompen: el vidrio dispara la alarma), gabinetes y caja
    ///   fuerte (pide la llave, que tiene el encargado: hay que apuntarle y pedírsela).
    /// - Al abrir un mueble lo que hay (la plata como "Efectivo") queda tapado en su grilla, que se abre en pantalla y
    ///   se revela de a uno; se pasa a la mochila lo que sirva, de a uno (GDD §5.6 y §17). Se puede volver a revisar.
    /// - Menú chico junto al objeto con 1 a 3 acciones; cada acción se mantiene (Iniciar → Completar / Cancelar).
    /// - Cuando alguien avisa, el golpe queda denunciado (la policía IA, <c>PoliceSystem</c>, va al lugar); el ladrón
    ///   se escapa alejándose sin policía encima, o lo arrestan (<see cref="RobberArrested"/>) y pierde lo que lleva.
    /// - La fama del ladrón (en <see cref="HeistInput"/>) da chance de un objeto extra.
    /// Solo el ladrón puede robar.
    /// </summary>
    public static class HeistSystem
    {
        public static void Tick(HeistState state, CharacterState thief, bool isRobber, in HeistInput input, Backpack bag,
            HeistTuning tuning, ShopLayout layout, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (thief == null) throw new ArgumentNullException(nameof(thief));
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            state.Events.Clear();
            state.ExtraLootChance = input.ExtraLootChance;

            if (state.Outcome != HeistOutcome.InProgress)
            {
                state.Menu.Clear();
                CloseContainer(state);
                UpdateReopen(state, thief, layout, deltaTime);
                return;
            }

            UpdateThief(state, thief, isRobber, layout);
            UpdateEmployees(state, thief, isRobber, tuning, layout, deltaTime);
            UpdateCustomers(state, thief, isRobber, tuning, layout, deltaTime);
            BuildMenu(state, thief, isRobber, bag, tuning, layout);
            UpdateAction(state, thief, input, bag, tuning, layout, deltaTime);
            UpdateBrowsing(state, thief, tuning, layout);
            UpdateReveal(state, tuning, deltaTime);
            UpdateTaking(state, bag, tuning, deltaTime);
            UpdateAlarm(state, tuning, deltaTime);
            UpdateOutcome(state, thief, input, tuning, layout);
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

        private static void BuildMenu(HeistState state, CharacterState thief, bool isRobber, Backpack bag, HeistTuning tuning,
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
                    FixtureRuntime runtime = state.Fixtures[i];
                    if (runtime.Opened && (runtime.Contents == null || runtime.Contents.IsEmpty)) continue;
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
            // La ganzúa es un objeto de la mochila: sin ninguna, solo queda romper.
            BlockReason picks = robber != BlockReason.None ? robber
                : bag.Grid.CountOf(LootItem.LockpickName) > 0 ? BlockReason.None : BlockReason.NeedsLockpick;
            if (menu.Index >= 0 && menu.Kind != HeistSpotKind.Employee && state.Fixtures[menu.Index].Opened)
            {
                menu.Options.Add(new HeistOption(HeistAction.Browse, robber));
                return;
            }
            switch (menu.Kind)
            {
                case HeistSpotKind.AlarmPanel:
                    menu.Options.Add(new HeistOption(HeistAction.TamperPanel, robber));
                    menu.Options.Add(new HeistOption(HeistAction.SmashPanel, robber));
                    break;
                case HeistSpotKind.ServiceDoorOutside:
                    menu.Options.Add(new HeistOption(HeistAction.ForceDoor, robber));
                    menu.Options.Add(new HeistOption(HeistAction.PickDoor, picks));
                    break;
                case HeistSpotKind.ServiceDoorInside:
                    menu.Options.Add(new HeistOption(HeistAction.OpenDoor, robber));
                    break;
                case HeistSpotKind.Register:
                    menu.Options.Add(new HeistOption(HeistAction.BreakRegister, robber));
                    menu.Options.Add(new HeistOption(HeistAction.PickRegister, picks));
                    break;
                case HeistSpotKind.DisplayCase:
                    menu.Options.Add(new HeistOption(HeistAction.SmashCase, robber));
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

        private static void UpdateAction(HeistState state, CharacterState thief, in HeistInput input, Backpack bag,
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

        private static void Complete(HeistState state, HeistAction action, int index, Backpack bag, HeistTuning tuning,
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
                    bag.Grid.TakeOne(LootItem.LockpickName);
                    state.ServiceDoor = DoorState.Open;
                    state.Events.Add(HeistEvent.DoorPicked);
                    state.Events.Add(HeistEvent.LockpickUsed);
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
                case HeistAction.BreakRegister:
                    state.Events.Add(HeistEvent.RegisterBroken);
                    TripAlarm(state, tuning);
                    TakeLoot(state, index, bag, layout);
                    break;
                case HeistAction.PickRegister:
                    bag.Grid.TakeOne(LootItem.LockpickName);
                    state.Events.Add(HeistEvent.LockpickUsed);
                    TakeLoot(state, index, bag, layout);
                    break;
                case HeistAction.SearchCabinet:
                case HeistAction.OpenSafeWithKey:
                    TakeLoot(state, index, bag, layout);
                    break;
                case HeistAction.Browse:
                    OpenContainer(state, index);
                    break;
                case HeistAction.AskForKey:
                    state.Employees[index].GaveKey = true;
                    state.HasKey = true;
                    state.Events.Add(HeistEvent.KeyObtained);
                    break;
            }
        }

        /// <summary>Abre el mueble: la plata al bolsillo, los objetos a la grilla del mueble (que se abre en pantalla).</summary>
        private static void TakeLoot(HeistState state, int fixture, Backpack bag, ShopLayout layout)
        {
            FixtureRuntime runtime = state.Fixtures[fixture];
            FixtureSpec spec = layout.Fixtures[fixture];
            runtime.Opened = true;
            LootContents loot = LootRoller.Roll(spec.Loot, state.Random);
            runtime.Contents = new GridInventory(spec.GridWidth, spec.GridHeight);
            if (loot.Cash > 0) runtime.Contents.TryAutoPlace(new LootItem(LootItem.CashName, loot.Cash));
            foreach (LootItem item in loot.Items) runtime.Contents.TryAutoPlace(item);
            if (layout.BonusItems.Count > 0 && state.ExtraLootChance > 0f && state.Random.NextDouble() < state.ExtraLootChance)
            {
                LootItem bonus = layout.BonusItems[state.Random.Next(layout.BonusItems.Count)];
                if (runtime.Contents.TryAutoPlace(bonus) != null)
                {
                    state.LastBonus = bonus.Name;
                    state.Events.Add(HeistEvent.BonusLoot);
                }
            }
            // Todo tapado: se revela de arriba abajo y de izquierda a derecha.
            runtime.Hidden.Clear();
            runtime.Hidden.AddRange(runtime.Contents.Items);
            runtime.Hidden.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            state.RevealTimer = 0f;
            state.LastLoot = loot;
            state.LastLootFixture = fixture;
            state.Events.Add(HeistEvent.LootTaken);
            if (!runtime.Contents.IsEmpty) OpenContainer(state, fixture);
        }

        private static void OpenContainer(HeistState state, int fixture)
        {
            if (state.BrowsingFixture == fixture) return;
            state.BrowsingFixture = fixture;
            state.Events.Add(HeistEvent.ContainerOpened);
        }

        /// <summary>Cierra la grilla del mueble (la pantalla lo pide al cerrar la ventana).</summary>
        public static void CloseContainer(HeistState state)
        {
            state.Taking.Clear();
            state.TakeTimer = 0f;
            state.RevealTimer = 0f;
            if (state.BrowsingFixture < 0) return;
            state.BrowsingFixture = -1;
            state.Events.Add(HeistEvent.ContainerClosed);
        }

        /// <summary>Si el ladrón se aleja del mueble, la grilla se cierra.</summary>
        private static void UpdateBrowsing(HeistState state, CharacterState thief, HeistTuning tuning, ShopLayout layout)
        {
            if (state.BrowsingFixture < 0) return;
            Vec3 stand = layout.Fixtures[state.BrowsingFixture].Position;
            if ((thief.Position - stand).HorizontalLength > tuning.InteractDistance * 1.5f) CloseContainer(state);
        }

        /// <summary>
        /// Pide pasar un objeto. Del mueble abierto a la mochila entra en la fila (<see cref="HeistTuning.TakeItemSeconds"/>
        /// cada uno); devolverlo al mueble o acomodarlo es al instante. <paramref name="quick"/>: al primer lugar libre.
        /// </summary>
        public static bool RequestMove(HeistState state, GridInventory from, GridItem item, GridInventory to, int x, int y,
            bool rotated, bool quick)
        {
            if (state.BrowsingFixture < 0 || state.Outcome != HeistOutcome.InProgress) return false;
            GridInventory container = state.Fixtures[state.BrowsingFixture].Contents;
            if (from == container && state.Fixtures[state.BrowsingFixture].IsHidden(item)) return false;
            if (from != container || to == container)
                return quick ? GridInventory.TryQuickMove(from, item, to) : GridInventory.TryMove(from, item, to, x, y, rotated);
            if (state.Taking.Exists(p => p.Item == item)) return false;
            state.Taking.Add(new PendingTake { Item = item, To = to, X = x, Y = y, Rotated = rotated, Quick = quick });
            return true;
        }

        /// <summary>Cuánto le falta al objeto para pasar: 0 a 1 si se está pasando, 0 si espera en la fila, -1 si no está.</summary>
        public static float TakeProgress(HeistState state, GridItem item, HeistTuning tuning)
        {
            int at = state.Taking.FindIndex(p => p.Item == item);
            if (at < 0) return -1f;
            if (at > 0) return 0f;
            return Math.Clamp(state.TakeTimer / Math.Max(tuning.TakeItemSeconds, 0.01f), 0f, 1f);
        }

        /// <summary>Lo que falta para revelar la próxima cosa del mueble abierto (0 a 1), o -1 si no queda nada tapado.</summary>
        public static float RevealProgress(HeistState state, HeistTuning tuning)
        {
            if (state.BrowsingFixture < 0 || state.Fixtures[state.BrowsingFixture].Hidden.Count == 0) return -1f;
            return Math.Clamp(state.RevealTimer / Math.Max(tuning.RevealItemSeconds, 0.01f), 0f, 1f);
        }

        private static void UpdateReveal(HeistState state, HeistTuning tuning, float deltaTime)
        {
            if (state.BrowsingFixture < 0) return;
            FixtureRuntime fixture = state.Fixtures[state.BrowsingFixture];
            if (fixture.Hidden.Count == 0)
            {
                state.RevealTimer = 0f;
                return;
            }
            state.RevealTimer += deltaTime;
            float seconds = Math.Max(tuning.RevealItemSeconds, 0f);
            while (fixture.Hidden.Count > 0 && state.RevealTimer >= seconds)
            {
                state.RevealTimer -= seconds;
                fixture.Hidden.RemoveAt(0);
                state.Events.Add(HeistEvent.ItemRevealed);
            }
            if (fixture.Hidden.Count == 0) state.RevealTimer = 0f;
        }

        private static void UpdateTaking(HeistState state, Backpack bag, HeistTuning tuning, float deltaTime)
        {
            if (state.BrowsingFixture < 0 || state.Taking.Count == 0)
            {
                state.Taking.Clear();
                state.TakeTimer = 0f;
                return;
            }
            GridInventory container = state.Fixtures[state.BrowsingFixture].Contents;
            state.TakeTimer += deltaTime;
            while (state.Taking.Count > 0 && state.TakeTimer >= tuning.TakeItemSeconds)
            {
                state.TakeTimer -= tuning.TakeItemSeconds;
                PendingTake take = state.Taking[0];
                state.Taking.RemoveAt(0);
                if (take.Item.Item.IsCash && take.To == bag.Grid)
                {
                    // El efectivo no ocupa lugar en la mochila: se suma a la plata encima.
                    if (!container.Remove(take.Item)) continue;
                    bag.AddCash(take.Item.Value);
                    state.TakenValue += take.Item.Value;
                    state.LastCash = take.Item.Value;
                    state.Events.Add(HeistEvent.CashTaken);
                    state.Events.Add(HeistEvent.ItemTaken);
                    continue;
                }
                bool moved = take.Quick
                    ? GridInventory.TryQuickMove(container, take.Item, take.To)
                    : GridInventory.TryMove(container, take.Item, take.To, take.X, take.Y, take.Rotated)
                      || GridInventory.TryQuickMove(container, take.Item, take.To);
                if (moved) state.Events.Add(HeistEvent.ItemTaken);
            }
            if (state.Taking.Count == 0) state.TakeTimer = 0f;
        }

        /// <summary>
        /// Pasa un objeto de la grilla de un mueble a la mochila (o al revés), a una celda dada.
        /// Solo con la grilla de ese mueble abierta.
        /// </summary>
        public static bool MoveBetween(HeistState state, GridInventory from, GridItem item, GridInventory to, int x, int y,
            bool rotated)
        {
            if (state.BrowsingFixture < 0 || state.Outcome != HeistOutcome.InProgress) return false;
            return GridInventory.TryMove(from, item, to, x, y, rotated);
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
            state.Events.Add(HeistEvent.PoliceDispatched);
        }

        /// <summary>La policía llegó al local (lo decide la policía IA).</summary>
        public static void PoliceArrived(HeistState state)
        {
            if (state.Police != PoliceState.Dispatched || state.Outcome != HeistOutcome.InProgress) return;
            state.Police = PoliceState.OnScene;
            state.Events.Add(HeistEvent.PoliceArrived);
        }

        /// <summary>
        /// Lo esposaron (lo decide la policía IA): si había un golpe en curso, termina en arresto y se pierde
        /// lo que llevaba encima. Devuelve lo que perdió.
        /// </summary>
        public static int RobberArrested(HeistState state, Backpack bag, HeistTuning tuning)
        {
            int lost = bag.Clear();
            if (state.Outcome == HeistOutcome.InProgress && state.Started)
            {
                Finish(state, HeistOutcome.Arrested, tuning);
                state.LostValue = lost;
                state.Events.Add(HeistEvent.Arrested);
            }
            return lost;
        }

        private static void UpdateOutcome(HeistState state, CharacterState thief, in HeistInput input, HeistTuning tuning,
            ShopLayout layout)
        {
            if (!state.Started || state.ThiefInside) return;
            bool farFromShop = (thief.Position - layout.FrontDoorOutside).HorizontalLength >= tuning.EscapeDistance;
            if (farFromShop && !input.PoliceOnTail)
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
