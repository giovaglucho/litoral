using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Heists
{
    /// <summary>Estado de un golpe chico a un local: alarma, puertas, personas, muebles, menú y policía.</summary>
    public sealed class HeistState
    {
        public HeistState(ShopLayout layout, int seed = 1)
        {
            Random = new System.Random(seed);
            Fixtures = new FixtureRuntime[layout.Fixtures.Count];
            for (int i = 0; i < Fixtures.Length; i++) Fixtures[i] = new FixtureRuntime();
            Employees = new EmployeeRuntime[layout.Employees.Count];
            for (int i = 0; i < Employees.Length; i++) Employees[i] = new EmployeeRuntime();
            Customers = new CustomerRuntime[layout.Customers.Count];
            for (int i = 0; i < Customers.Length; i++)
            {
                CustomerSpec spec = layout.Customers[i];
                Customers[i] = new CustomerRuntime
                {
                    Body = new CharacterState { Position = spec.Position, FacingYaw = spec.FacingYaw, Grounded = true },
                };
            }
        }

        public HeistOutcome Outcome = HeistOutcome.InProgress;
        /// <summary>El ladrón ya hizo algo (entró como ladrón o tocó algo): desde acá puede escaparse.</summary>
        public bool Started;

        public AlarmState Alarm = AlarmState.Armed;
        /// <summary>Segundos que faltan para que suene (en cuenta regresiva).</summary>
        public float AlarmCountdown;
        /// <summary>Rompieron el panel: un vecino va a avisar.</summary>
        public bool NeighborCallPending;
        public float NeighborCallTimer;

        public DoorState ServiceDoor = DoorState.Locked;

        /// <summary>Ambiente donde está el ladrón (-1 = afuera).</summary>
        public int ThiefRoom = -1;
        public bool ThiefInside => ThiefRoom >= 0;
        public bool HasKey;

        public readonly FixtureRuntime[] Fixtures;
        public readonly EmployeeRuntime[] Employees;
        public readonly CustomerRuntime[] Customers;

        public readonly HeistMenu Menu = new HeistMenu();
        /// <summary>Acción con barra en curso (o null).</summary>
        public HoldAction Active;
        public HeistAction ActiveAction;
        public HeistSpotKind ActiveKind;
        public int ActiveIndex;
        /// <summary>Después de completar una acción hay que soltar la tecla para empezar otra.</summary>
        public bool WaitRelease;

        /// <summary>Lo último que se sacó (para el aviso) y de qué mueble.</summary>
        public LootContents LastLoot;
        public int LastLootFixture = -1;
        /// <summary>Mueble cuya grilla está abierta en pantalla (-1 = ninguno).</summary>
        public int BrowsingFixture = -1;
        /// <summary>Valor de todo lo que se sacó en este golpe.</summary>
        public int TakenValue;

        /// <summary>Objetos esperando para pasar del mueble abierto a la mochila (el primero se está pasando).</summary>
        public readonly System.Collections.Generic.List<PendingTake> Taking = new System.Collections.Generic.List<PendingTake>();
        public float TakeTimer;
        /// <summary>Lo que lleva revelándose la próxima cosa tapada del mueble abierto.</summary>
        public float RevealTimer;
        /// <summary>Lo último en efectivo que pasó a la mochila (para el aviso).</summary>
        public int LastCash;
        /// <summary>Lo que se perdió al ser arrestado.</summary>
        public int LostValue;

        public PoliceState Police = PoliceState.None;
        /// <summary>Estimación de cuánto falta para que llegue la policía (la pone la policía IA).</summary>
        public float PoliceEta;

        /// <summary>Segundos hasta que el local vuelva a abrir (después del golpe).</summary>
        public float ReopenTimer;
        public bool ReadyToReopen;

        /// <summary>Efectos de la fama en este tick (los pone <see cref="HeistInput"/>).</summary>
        public float ExtraLootChance;
        /// <summary>Azar del golpe (objetos extra). Con semilla: se puede repetir.</summary>
        public readonly System.Random Random;
        /// <summary>El último objeto extra encontrado (para el aviso).</summary>
        public string LastBonus;

        public readonly List<HeistEvent> Events = new List<HeistEvent>();
    }
}
