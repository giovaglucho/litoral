using System.Collections.Generic;
using Litoral.Simulation.Characters;

namespace Litoral.Simulation.Robbery
{
    /// <summary>Estado de un golpe a un local chico: alarma, empleado, caja, botín y policía.</summary>
    public sealed class RobberyState
    {
        public RobberyState(RobberyTuning tuning)
        {
            Panel = new HoldAction(tuning.PanelTamperSeconds);
            Register = new HoldAction(tuning.RegisterOpenSeconds);
        }

        public RobberyOutcome Outcome = RobberyOutcome.InProgress;

        public AlarmState Alarm = AlarmState.Armed;
        /// <summary>Segundos que faltan para que suene (en cuenta regresiva).</summary>
        public float AlarmCountdown;

        public EmployeeState Employee = EmployeeState.Calm;
        /// <summary>Segundos desde que el ladrón entró por primera vez.</summary>
        public float SinceThiefEntered;
        public bool ThiefEntered;
        public bool ThiefInside;

        public readonly HoldAction Panel;
        public readonly HoldAction Register;

        /// <summary>Plata en la mochila del ladrón.</summary>
        public int Loot;
        /// <summary>Plata secuestrada al arrestarlo.</summary>
        public int LootLost;

        public PoliceState Police = PoliceState.None;
        /// <summary>Segundos que faltan para que llegue el policía.</summary>
        public float PoliceEta;
        /// <summary>El policía (existe desde que llega).</summary>
        public CharacterState Officer;
        public float ArrestProgress;

        public readonly List<RobberyEvent> Events = new List<RobberyEvent>();

        /// <summary>Qué acción con barra se puede hacer acá (o ninguna).</summary>
        public HoldAction AvailableAction;
    }
}