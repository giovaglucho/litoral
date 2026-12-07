using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Robbery
{
    /// <summary>
    /// Reglas de un golpe chico, un tick a la vez: panel de alarma (afuera), entrada a la fuerza con
    /// cuenta regresiva, empleado que levanta las manos si se lo apunta (o avisa si no), caja que se abre
    /// manteniendo una tecla, policía que llega y persigue, escape o arresto.
    /// </summary>
    public static class RobberySystem
    {
        public static void Tick(RobberyState state, CharacterState thief, in RobberyInput input, RobberyTuning tuning,
            KioskLayout layout, MovementTuning officerTuning, ICharacterCollision officerCollision, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (thief == null) throw new ArgumentNullException(nameof(thief));
            state.Events.Clear();
            if (state.Outcome != RobberyOutcome.InProgress) return;

            UpdateEntry(state, thief, tuning, layout, deltaTime);
            UpdateEmployee(state, thief, tuning, layout);
            UpdateActions(state, thief, input, tuning, layout, deltaTime);
            UpdateAlarm(state, tuning, deltaTime);
            UpdatePolice(state, thief, tuning, layout, officerTuning, officerCollision, deltaTime);
            UpdateOutcome(state, thief, tuning, layout, deltaTime);
        }

        private static void UpdateEntry(RobberyState state, CharacterState thief, RobberyTuning tuning,
            KioskLayout layout, float deltaTime)
        {
            state.ThiefInside = layout.IsInside(thief.Position);
            if (state.ThiefInside && !state.ThiefEntered)
            {
                state.ThiefEntered = true;
                // Entrar a la fuerza con la alarma activa dispara la cuenta regresiva.
                if (state.Alarm == AlarmState.Armed)
                {
                    state.Alarm = AlarmState.Countdown;
                    state.AlarmCountdown = tuning.AlarmCountdownSeconds;
                    state.Events.Add(RobberyEvent.AlarmCountdownStarted);
                }
            }
            if (state.ThiefEntered) state.SinceThiefEntered += deltaTime;
        }

        private static void UpdateEmployee(RobberyState state, CharacterState thief, RobberyTuning tuning,
            KioskLayout layout)
        {
            if (state.Employee != EmployeeState.Calm || !state.ThiefEntered) return;

            if (state.ThiefInside && thief.Aiming && IsAimedAt(thief, layout.Employee, tuning))
            {
                state.Employee = EmployeeState.HandsUp;
                state.Events.Add(RobberyEvent.EmployeeHandsUp);
                return;
            }

            if (state.SinceThiefEntered >= tuning.EmployeeReactionSeconds)
            {
                state.Employee = EmployeeState.Alerted;
                state.Events.Add(RobberyEvent.EmployeeAlerted);
                Dispatch(state, tuning);
            }
        }

        /// <summary>El ladrón apunta hacia el empleado, cerca y dentro de un cono.</summary>
        public static bool IsAimedAt(CharacterState thief, Vec3 target, RobberyTuning tuning)
        {
            Vec3 to = (target - thief.Position).Horizontal;
            float distance = to.HorizontalLength;
            if (distance > tuning.AimControlDistance) return false;
            if (distance < 0.01f) return true;
            float heading = Angles.HeadingOf(to.X, to.Z);
            return MathF.Abs(Angles.Delta(thief.FacingYaw, heading)) <= tuning.AimControlConeDegrees;
        }

        private static void UpdateActions(RobberyState state, CharacterState thief, in RobberyInput input,
            RobberyTuning tuning, KioskLayout layout, float deltaTime)
        {
            bool still = thief.HorizontalSpeed <= tuning.CancelSpeed;
            bool panelHere = !state.ThiefInside && Near(thief, layout.Panel, tuning)
                && (state.Alarm == AlarmState.Armed || state.Alarm == AlarmState.Countdown) && !state.Panel.Done;
            bool registerHere = state.ThiefInside && Near(thief, layout.Register, tuning) && !state.Register.Done;
            state.AvailableAction = panelHere ? state.Panel : registerHere ? state.Register : null;

            HoldResult panel = state.Panel.Tick(input.InteractHeld, panelHere && still, deltaTime);
            if (panel == HoldResult.Completed)
            {
                state.Alarm = AlarmState.Disabled;
                state.Events.Add(RobberyEvent.PanelTampered);
            }

            HoldResult register = state.Register.Tick(input.InteractHeld, registerHere && still, deltaTime);
            if (register == HoldResult.Completed)
            {
                state.Loot += tuning.RegisterCash;
                state.Events.Add(RobberyEvent.RegisterOpened);
            }

            if (panel == HoldResult.Cancelled || register == HoldResult.Cancelled)
            {
                state.Events.Add(RobberyEvent.ActionCancelled);
            }
        }

        private static void UpdateAlarm(RobberyState state, RobberyTuning tuning, float deltaTime)
        {
            if (state.Alarm != AlarmState.Countdown) return;
            state.AlarmCountdown -= deltaTime;
            if (state.AlarmCountdown > 0f) return;
            state.AlarmCountdown = 0f;
            state.Alarm = AlarmState.Ringing;
            state.Events.Add(RobberyEvent.AlarmRinging);
            Dispatch(state, tuning);
        }

        private static void Dispatch(RobberyState state, RobberyTuning tuning)
        {
            if (state.Police != PoliceState.None) return;
            state.Police = PoliceState.Dispatched;
            state.PoliceEta = tuning.PoliceResponseSeconds;
            state.Events.Add(RobberyEvent.PoliceDispatched);
        }

        private static void UpdatePolice(RobberyState state, CharacterState thief, RobberyTuning tuning,
            KioskLayout layout, MovementTuning officerTuning, ICharacterCollision officerCollision, float deltaTime)
        {
            if (state.Police == PoliceState.Dispatched)
            {
                state.PoliceEta -= deltaTime;
                if (state.PoliceEta > 0f) return;
                state.PoliceEta = 0f;
                state.Police = PoliceState.OnScene;
                Vec3 toDoor = layout.Door - layout.PoliceSpawn;
                state.Officer = new CharacterState
                {
                    Position = layout.PoliceSpawn,
                    FacingYaw = Angles.HeadingOf(toDoor.X, toDoor.Z),
                };
                state.Events.Add(RobberyEvent.PoliceArrived);
            }

            if (state.Police != PoliceState.OnScene) return;
            CharacterInput order = PoliceBrain.Think(state.Officer, thief, layout);
            CharacterMovementSystem.Tick(state.Officer, order, officerTuning, officerCollision, deltaTime);
        }

        private static void UpdateOutcome(RobberyState state, CharacterState thief, RobberyTuning tuning,
            KioskLayout layout, float deltaTime)
        {
            if (state.Officer != null)
            {
                Vec3 gap = thief.Position - state.Officer.Position;
                bool close = gap.HorizontalLength <= tuning.ArrestDistance && MathF.Abs(gap.Y) < 1.5f;
                state.ArrestProgress = close ? state.ArrestProgress + deltaTime : 0f;
                if (state.ArrestProgress >= tuning.ArrestSeconds)
                {
                    state.Outcome = RobberyOutcome.Arrested;
                    state.LootLost = state.Loot;
                    state.Loot = 0;
                    state.Events.Add(RobberyEvent.Arrested);
                    return;
                }
            }

            if (state.Loot <= 0 || state.ThiefInside) return;
            bool farFromShop = (thief.Position - layout.Door).HorizontalLength >= tuning.EscapeDistance;
            bool lostThePolice = state.Officer == null
                || (thief.Position - state.Officer.Position).HorizontalLength >= tuning.LoseDistance;
            if (farFromShop && lostThePolice)
            {
                state.Outcome = RobberyOutcome.Escaped;
                state.Events.Add(RobberyEvent.Escaped);
            }
        }

        private static bool Near(CharacterState thief, Vec3 point, RobberyTuning tuning) =>
            (thief.Position - point).HorizontalLength <= tuning.InteractDistance && MathF.Abs(thief.Position.Y - point.Y) < 1.2f;
    }
}