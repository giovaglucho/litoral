using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Fencing;
using Litoral.Client.Inventory;
using Litoral.Client.Roles;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Demo grabada del golpe chico. Con "-demo-golpe &lt;carpeta&gt;" el jugador llega al kiosco como vecino
    /// (el menú no lo deja robar), se pone el pasamontañas, anula el panel de alarma, fuerza la puerta de servicio,
    /// le pide la llave al encargado, abre la caja fuerte y el gabinete, pasa al salón (un cliente quiere salir
    /// corriendo: se le apunta), controla al cajero, abre la caja, rompe una vitrina y se escapa.
    /// Con "-arresto" entra por adelante sin controlar a nadie y lo arrestan; con "-reducidor" abre las vitrinas y el
    /// gabinete en silencio, pasa a la mochila lo que entra (no entra todo), se escapa, camina hasta el furgón del
    /// reducidor, le vende todo y junta la plata de la mesa.
    /// Con "-reducidor -fama-puntos N -semilla 1" (H2.5) sube de fama en el camino y la primera vitrina trae un extra.
    /// Con "-policia" (H2.6) roba la caja sin controlar a nadie, espera a la patrulla, escapa doblando esquinas, se
    /// agacha y espera a que lo dejen de buscar.
    /// Con "-rendicion" (H2.7) roba la caja, espera a la patrulla, se rinde (X) y lo esposan; ve el parte y reaparece.
    /// Cada frame se guarda como JPG y al final se cierra.
    /// </summary>
    public sealed class HeistDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 150;
        private const float Arrive = 0.35f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private ShopSite site;
        [SerializeField] private Barrio.PassMonitor monitor;
        [SerializeField] private InventoryUi inventory;
        [SerializeField] private FenceController fence;
        [SerializeField] private Litoral.Client.Police.PoliceController police;
        [SerializeField] private Litoral.Client.Custody.CustodyController custody;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private Transform frame;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 8f;
        private bool finished;

        private sealed class Step
        {
            public string Name;
            public Func<CharacterState, float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool HoldMask;
            public int Option = -1;
            public Action Begin;
            public bool Begun;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-golpe");
            if (folder == null)
            {
                enabled = false;
                return;
            }

            Directory.CreateDirectory(folder);
            Time.captureFramerate = FramesPerSecond;
            QualitySettings.vSyncCount = 0;
            shoulderCamera.ExternalControl = true;
            frame = site.transform.parent;
            if (CommandLine.Has("-ganzua")) BuildLockpickSteps();
            else if (CommandLine.Has("-arresto")) BuildArrestSteps();
            else if (CommandLine.Has("-rendicion")) BuildSurrenderSteps();
            else if (CommandLine.Has("-plata")) BuildCashFenceSteps();
            else if (CommandLine.Has("-reducidor")) BuildFenceSteps();
            else if (CommandLine.Has("-policia")) BuildPoliceSteps();
            else BuildSteps();
        }

        private void Start()
        {
            Vector3 start = P(-7f, -1.6f);
            yaw = Heading(start, P(6.5f, -1.2f));
            character.Teleport(start, yaw);
            monitor.Teleport(start);
            character.SetInputSource(this);
            // Sesión 19: "-con-equipo" arranca con la mochila mediana comprada (6 × 4) y "-ganzua" además con 3 ganzúas.
            if (CommandLine.Has("-con-equipo") || CommandLine.Has("-ganzua")) heist.Bag.Upgrade(6, 4);
            if (CommandLine.Has("-ganzua")) heist.Bag.Grid.Add(new LootItem(LootItem.LockpickName, 50, 1, 1, ItemRarity.Common, 20), 3);
            if (CommandLine.Has("-plata")) FillForCashDemo(heist.Bag.Grid);
            StartCoroutine(Record());
        }

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro).</summary>
        private Vector3 P(float x, float y) => frame.TransformPoint(new Vector3(x, 0f, y));

        private void BuildSteps()
        {
            HeistState S() => heist.State;
            Vector3 panel = site.Panel.position;
            Vector3 manager = site.Employees[1].Spot.position;
            Vector3 cashier = site.Employees[0].Spot.position;

            Walk("llegar al panel como vecino", panel);
            Add("ver que no se puede", (s, t) => t >= 2.2f, (s, t) => Face(P(6.5f, 0f)), option: 0);
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(6.5f, 0f)), holdMask: true);
            Add("pausa", (s, t) => t >= 1.2f, (s, t) => Face(P(6.5f, 0f)));
            Add("manipular el panel", (s, t) => S().Alarm == AlarmState.Disabled || t > 12f, (s, t) => Face(P(6.5f, 0f)), option: 0);
            Walk("ir al pasillo", P(8.45f, -0.9f));
            Walk("ir a la puerta de servicio", site.ServiceDoorOutside.position);
            Add("forzar la puerta", (s, t) => S().ServiceDoor == DoorState.Open || t > 6f, (s, t) => Face(P(7.1f, 11.1f)), option: 0);
            Add("pausa", (s, t) => t >= 0.8f, (s, t) => Face(P(6f, 11.1f)));
            Walk("entrar al depósito", P(5.6f, 11.3f));
            Add("apuntar al encargado", (s, t) => S().Employees[1].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(manager));
            Walk("acercarse", P(4.4f, 11.7f), aim: manager);
            Add("pedir la llave", (s, t) => S().HasKey || t > 5f, (s, t) => Aim(manager), option: 0);
            Walk("ir a la caja fuerte", site.Fixtures[4].Stand.position, aim: manager);
            Add("abrir la caja fuerte", (s, t) => S().Fixtures[4].Opened || t > 10f, (s, t) => Face(P(3.0f, 13.4f)), option: 0);
            TakeAll("la caja fuerte");
            Walk("ir al gabinete", site.Fixtures[3].Stand.position);
            Add("revisar el gabinete", (s, t) => S().Fixtures[3].Opened || t > 8f, (s, t) => Face(P(0.4f, 9.6f)), option: 0);
            TakeAll("el gabinete");
            Walk("ir a la puerta del salón", P(1.35f, 8.7f));
            Walk("entrar al salón", P(1.5f, 7.2f));
            Add("apuntar al cliente que huye",
                (s, t) => S().Customers[1].State == CustomerState.Down || S().Customers[1].State == CustomerState.Gone || t > 3f,
                (s, t) => Aim(heist.State.Customers[1].Body.Position.ToUnity()));
            Add("apuntar al cajero", (s, t) => S().Employees[0].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(cashier));
            Walk("ir a la caja", P(3.6f, 6.6f), aim: cashier);
            Walk("ponerse frente a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            TakeAll("la caja");
            Walk("rodear el mostrador", P(5.8f, 5.8f));
            Walk("bajar", P(5.8f, 3.9f));
            Walk("ir a la vitrina", site.Fixtures[2].Stand.position);
            Add("romper el vidrio", (s, t) => S().Fixtures[2].Opened || t > 4f, (s, t) => Face(P(0.5f, 3.9f)), option: 0);
            TakeAll("la vitrina");
            Walk("ir a la puerta", site.FrontDoorInside.position, sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("escaparse", P(-62f, -1.6f), sprint: true, until: () => S().Outcome != HeistOutcome.InProgress);
            Add("final", (s, t) => t >= 4.5f, (s, t) => Face(P(-80f, -1.6f)));
        }

        /// <summary>Variante "-arresto": entra a cara cubierta por adelante, no controla a nadie y espera a la policía.</summary>
        private void BuildArrestSteps()
        {
            HeistState S() => heist.State;
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", P(5.6f, 3.0f));
            Walk("rodear el mostrador", P(5.9f, 5.9f));
            Walk("ir a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            TakeAll("la caja");
            Walk("volver a rodear el mostrador", P(5.9f, 5.9f), sprint: true);
            Walk("ir a la puerta", P(5.6f, 2.6f), sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("esperar en la vereda", P(-4f, -1.6f));
            Add("esperar a la policía", (s, t) => S().Outcome != HeistOutcome.InProgress || t > 60f, (s, t) => Face(P(-30f, -6f)));
            ReportSteps();
            // Con "-con-equipo": reaparece con la mochila de arranque (perdió también la comprada, por no rendirse).
            if (CommandLine.Has("-con-equipo"))
            {
                Add("la mochila de arranque", (s, t) => t >= 3.5f, (s, t) => Look(), begin: () => inventory.DemoBackpack(true));
                Add("final", (s, t) => t >= 0.8f, (s, t) => Look(), begin: () => inventory.DemoBackpack(false));
            }
        }

        /// <summary>
        /// Variante "-ganzua" (sesión 19): con la mochila mediana y 3 ganzúas. Abre la puerta de servicio y la caja con
        /// ganzúa (sin ruido, 3,1 s, gasta una cada vez); la vitrina solo se rompe y salta la alarma. Sale, se rinde, lo
        /// esposan y el parte dice que conservó el equipo; reaparece en el Parador con la mochila mediana vacía.
        /// </summary>
        private void BuildLockpickSteps()
        {
            HeistState S() => heist.State;
            Vector3 manager = site.Employees[1].Spot.position;
            Vector3 cashier = site.Employees[0].Spot.position;
            Add("mirar la mochila", (s, t) => t >= 3.2f, (s, t) => Face(P(5.2f, 0f)), begin: () => inventory.DemoBackpack(true));
            Add("cerrar la mochila", (s, t) => t >= 0.5f, (s, t) => Face(P(5.2f, 0f)), begin: () => inventory.DemoBackpack(false));
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Walk("ir al pasillo", P(8.45f, -0.9f));
            Walk("ir a la puerta de servicio", site.ServiceDoorOutside.position);
            Add("ver el menú (romper o ganzúa)", (s, t) => t >= 2.6f, (s, t) => Face(P(7.1f, 11.1f)));
            Add("abrir con ganzúa", (s, t) => S().ServiceDoor == DoorState.Open || t > 6f, (s, t) => Face(P(7.1f, 11.1f)), option: 1);
            Add("pausa", (s, t) => t >= 1.2f, (s, t) => Face(P(6f, 11.1f)));
            Walk("entrar al depósito", P(5.6f, 11.3f));
            Add("apuntar al encargado", (s, t) => S().Employees[1].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(manager));
            Walk("ir a la puerta del salón", P(1.35f, 8.7f), aim: manager);
            Walk("entrar al salón", P(1.5f, 7.2f));
            Add("apuntar al cliente que huye",
                (s, t) => S().Customers[1].State == CustomerState.Down || S().Customers[1].State == CustomerState.Gone || t > 3f,
                (s, t) => Aim(heist.State.Customers[1].Body.Position.ToUnity()));
            Add("apuntar al cajero", (s, t) => S().Employees[0].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(cashier));
            Walk("ir a la caja", P(3.6f, 6.6f), aim: cashier);
            Walk("ponerse frente a la caja", site.Fixtures[0].Stand.position);
            Add("ver el menú de la caja", (s, t) => t >= 2.4f, (s, t) => Face(P(4.4f, 4.9f)));
            Add("abrir la caja con ganzúa", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 1);
            TakeAll("la caja");
            Walk("rodear el mostrador", P(5.8f, 5.8f));
            Walk("bajar", P(5.8f, 3.9f));
            Walk("ir a la vitrina", site.Fixtures[2].Stand.position);
            Add("la vitrina: solo romper", (s, t) => t >= 2.4f, (s, t) => Face(P(0.5f, 3.9f)));
            Add("romper el vidrio", (s, t) => S().Fixtures[2].Opened || t > 4f, (s, t) => Face(P(0.5f, 3.9f)), option: 0);
            TakeAll("la vitrina");
            Walk("ir a la puerta", site.FrontDoorInside.position, sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("esperar en la vereda", P(-2f, -2.5f));
            Add("esperar a que lo vean", (s, t) => police.OnTail || t > 70f, (s, t) => Face(Chaser()));
            Add("rendirse (X)", (s, t) => custody.State.Status == Litoral.Simulation.Custody.CustodyStatus.Surrendered || t > 4f,
                (s, t) => Face(Chaser()), begin: () => custody.DemoHoldSurrender = true);
            Add("manos arriba", (s, t) => custody.State.InReport || t > 40f, (s, t) => Face(Chaser()),
                begin: () => custody.DemoHoldSurrender = false);
            Add("leer el parte (conservó el equipo)", (s, t) => t >= 6f, (s, t) => Look());
            Add("elegir el Parador", (s, t) => custody.State.Choice != null || t > 3f, (s, t) => Look(),
                begin: () => custody.Choose(Litoral.Simulation.Custody.RespawnPlace.Parador));
            Add("esperar la cuenta regresiva", (s, t) => !custody.State.InReport || t > 15f, (s, t) => Look());
            Add("reapareció", (s, t) => t >= 2.5f, (s, t) => Look());
            Add("la mochila mediana, vacía", (s, t) => t >= 3.5f, (s, t) => Look(), begin: () => inventory.DemoBackpack(true));
            Add("final", (s, t) => t >= 0.8f, (s, t) => Look(), begin: () => inventory.DemoBackpack(false));
        }

        /// <summary>Variante "-rendicion" (H2.7): roba la caja, espera a que lo vea la policía, se rinde y lo esposan.</summary>
        private void BuildSurrenderSteps()
        {
            HeistState S() => heist.State;
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", P(5.6f, 3.0f));
            Walk("rodear el mostrador", P(5.9f, 5.9f));
            Walk("ir a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            TakeAll("la caja");
            Walk("volver a rodear el mostrador", P(5.9f, 5.9f), sprint: true);
            Walk("ir a la puerta", P(5.6f, 2.6f), sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("esperar en la vereda", P(-2f, -2.5f));
            Add("esperar a que lo vean", (s, t) => police.OnTail || t > 70f, (s, t) => Face(Chaser()));
            Add("rendirse (X)", (s, t) => custody.State.Status == Litoral.Simulation.Custody.CustodyStatus.Surrendered || t > 4f,
                (s, t) => Face(Chaser()), begin: () => custody.DemoHoldSurrender = true);
            Add("manos arriba", (s, t) => custody.State.InReport || t > 40f, (s, t) => Face(Chaser()),
                begin: () => custody.DemoHoldSurrender = false);
            ReportSteps();
        }

        /// <summary>El parte en blanco y negro, elegir el Parador y reaparecer.</summary>
        private void ReportSteps()
        {
            Add("leer el parte", (s, t) => t >= 4f, (s, t) => Look());
            Add("elegir el Parador", (s, t) => custody.State.Choice != null || t > 3f, (s, t) => Look(),
                begin: () => custody.Choose(Litoral.Simulation.Custody.RespawnPlace.Parador));
            Add("esperar la cuenta regresiva", (s, t) => !custody.State.InReport || t > 15f, (s, t) => Look());
            Add("reapareció", (s, t) => t >= 4.5f, (s, t) => Look());
        }

        /// <summary>El policía que persigue o va al aviso más cercano (o un punto adelante si no hay).</summary>
        private Vector3 Chaser()
        {
            Vector3 me = character.transform.position;
            Vector3 best = me + Vector3.forward * 30f;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < police.Force.Officers.Length; i++)
            {
                var o = police.Force.Officers[i];
                if (o.Mode != Litoral.Simulation.Police.OfficerMode.Chase && o.Mode != Litoral.Simulation.Police.OfficerMode.Respond) continue;
                Vector3 at = police.Officers[i].transform.position;
                float d = (at - me).sqrMagnitude;
                if (d < distance)
                {
                    distance = d;
                    best = at;
                }
            }
            return best;
        }

        /// <summary>Variante "-policia": la policía IA atiende el aviso, lo persigue y lo pierde (H2.6).</summary>
        private void BuildPoliceSteps()
        {
            HeistState S() => heist.State;
            Litoral.Simulation.Police.PoliceForce F() => police.Force;
            // Hacia dónde huye: la esquina de la peatonal más lejos del policía que lo persigue.
            float side = 1f;
            Vector3 Corner1() => new Vector3(side < 0f ? 187.5f : 277.5f, 0f, 187.5f);
            Vector3 Corner2() => new Vector3(side < 0f ? 187.5f : 277.5f, 0f, 97.5f);
            Vector3 Hide() => new Vector3(side < 0f ? 135f : 330f, 0f, 101.5f);

            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", P(5.6f, 3.0f));
            Walk("rodear el mostrador", P(5.9f, 5.9f));
            Walk("ir a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            TakeAll("la caja");
            Walk("volver a rodear el mostrador", P(5.9f, 5.9f), sprint: true);
            Walk("ir a la puerta", P(5.6f, 2.6f), sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("esperar en la vereda", P(-2f, -2.5f));
            Add("esperar a que lo vean", (s, t) => police.OnTail || t > 70f, (s, t) => Face(Chaser()));
            Add("mirarlo un momento", (s, t) => t >= 1.8f, (s, t) => Face(Chaser()), begin: () =>
            {
                Vector3 me = character.transform.position;
                side = Chaser().x > me.x ? -1f : 1f;
            });
            WalkTo("huir por la peatonal", Corner1, sprint: true);
            WalkTo("doblar la esquina", Corner2, sprint: true);
            WalkTo("seguir hasta esconderse", Hide, sprint: true);
            Add("agacharse", (s, t) => t >= 0.2f, (s, t) =>
            {
                CharacterInput input = Face(Corner2());
                input.CrouchPressed = t < 0.05f;
                return input;
            });
            Add("esperar agachado", (s, t) => (!F().Hunting && t > 3f) || t > 50f, (s, t) => Face(Corner2()));
            Add("pararse", (s, t) => t >= 0.2f, (s, t) =>
            {
                CharacterInput input = Face(Corner2());
                input.CrouchPressed = t < 0.05f;
                return input;
            });
            Add("final", (s, t) => t >= 5f, (s, t) => Face(Corner2()));
        }

        private void WalkTo(string name, Func<Vector3> target, bool sprint = false) =>
            Add(name, (s, t) => Reached(s, target()) || t > 30f, (s, t) => GoTo(s, target(), sprint, null));

        /// <summary>
        /// Variante "-plata" (sesión 19, tarea 3): llega con la mochila llena de lo de golpes anteriores ($ 40.000 en dos pilas,
        /// un lingote de oro y más cosas).
        /// </summary>
        private static void FillForCashDemo(GridInventory bag)
        {
            bag.Add(LootItem.Money, 40000);
            // El lingote ocupa 2×1 y se apila de a 5 (A9, sesión 21): la mochila sigue llena con una cadenita en el hueco
            bag.TryPlace(new LootItem("Lingote de oro", 52000, 2, 1, ItemRarity.Legendary, 5), 3, 0, false);
            bag.TryPlace(new LootItem("Cadenita de oro", 900, 1, 1, ItemRarity.Uncommon), 2, 0, false);
            bag.TryPlace(new LootItem("Notebook", 900, 3, 2, ItemRarity.Uncommon), 0, 1, false);
            bag.TryPlace(new LootItem("Celular usado", 450, 1, 2, ItemRarity.Uncommon), 3, 1, false);
            bag.TryPlace(new LootItem("Reloj de pulsera", 600, 1, 1, ItemRarity.Uncommon), 4, 1, false);
            bag.TryPlace(new LootItem("Encendedor de colección", 300), 4, 2, false);
        }

        /// <summary>
        /// Variante "-plata": vende el lingote; la plata no entra toda (cada casilla junta hasta $ 25.000) y el resto queda en
        /// la mesa; vende la notebook para hacer lugar y junta lo que quedaba.
        /// </summary>
        private void BuildCashFenceSteps()
        {
            GridInventory Bag() => heist.Bag.Grid;
            GridInventory Offer() => fence.State.Offer;
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Add("la mochila llena: plata en pilas de hasta $ 25.000", (s, t) => t >= 4.2f, (s, t) => Look(), begin: () => inventory.DemoBackpack(true));
            Add("cerrar la mochila", (s, t) => t >= 0.4f, (s, t) => Look(), begin: () => inventory.DemoBackpack(false));
            Vector3 corner = P(48f, -6.5f);
            Walk("por la vereda hasta la esquina", corner, sprint: true);
            Walk("por la calle hasta el furgón", new Vector3(corner.x, 0f, fence.CounterPosition.z - 2.5f), sprint: true);
            Walk("ponerse frente a la mesa", fence.CounterPosition);
            Add("abrir la venta (E)", (s, t) => fence.State.Trading || t > 2f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.OpenOverride = true);
            Pause(0.6f);
            MoveItem("ofrecer el lingote", Bag, "Lingote de oro", Offer, 0, 0);
            Pause(0.8f);
            Press("vender", "Vender");
            Pause(0.6f);
            Press("cerrar la venta", "Cerrar");
            Add("ver la plata sobre la mesa", (s, t) => t >= 1.4f, (s, t) => Face(fence.VanPosition));
            Add("juntar la plata (E)", (s, t) => fence.State.Collect == null && t > 0.5f && fence.State.LastCollected > 0 || t > 8f,
                (s, t) => Face(fence.VanPosition), begin: () => fence.CollectOverride = true);
            Add("no entra toda: queda en la mesa", (s, t) => t >= 4.0f, (s, t) => Face(fence.VanPosition), begin: () => fence.CollectOverride = false);
            Add("abrir la venta otra vez (E)", (s, t) => fence.State.Trading || t > 2f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.OpenOverride = true);
            Pause(0.6f);
            MoveItem("ofrecer la notebook para hacer lugar", Bag, "Notebook", Offer, 0, 0);
            Pause(0.6f);
            Press("vender", "Vender");
            Pause(0.6f);
            Press("cerrar la venta", "Cerrar");
            Add("juntar lo que quedaba (E)", (s, t) => fence.State.TableCash == 0 || t > 8f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.CollectOverride = true);
            Add("mirar la mochila", (s, t) => t >= 4.0f, (s, t) => Face(fence.VanPosition),
                begin: () => { fence.CollectOverride = false; inventory.DemoBackpack(true); });
            Add("final", (s, t) => t >= 1.0f, (s, t) => Face(fence.VanPosition), begin: () => inventory.DemoBackpack(false));
        }

        /// <summary>Variante "-reducidor": mochila en grilla y venta al reducidor (H2.4).</summary>
        private void BuildFenceSteps()
        {
            HeistState S() => heist.State;
            GridInventory Bag() => heist.Bag.Grid;
            GridInventory Shelf(int fixture) => S().Fixtures[fixture].Contents;
            GridInventory Offer() => fence.State.Offer;
            Vector3 cashier = site.Employees[0].Spot.position;
            Vector3 manager = site.Employees[1].Spot.position;
            // Variante con fama (H2.5, GDD 3.0): el solo arranca en 4 (+35 %), sube a 5 (+50 %) en el camino y la primera vitrina trae un objeto extra.
            bool famous = CommandLine.Has("-fama-puntos");
            string Bonus() => S().LastBonus ?? "";

            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            if (famous) Add("mirar la fama (de 4 sube a 5)", (s, t) => t >= 3.5f, (s, t) => Face(P(5.2f, 0f)));
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", P(5.4f, 2.2f));
            Add("apuntar al cliente que huye",
                (s, t) => S().Customers[1].State == CustomerState.Down || S().Customers[1].State == CustomerState.Gone || t > 3f,
                (s, t) => Aim(heist.State.Customers[1].Body.Position.ToUnity()));
            Add("apuntar al cajero", (s, t) => S().Employees[0].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(cashier));
            Walk("ir a la vitrina", site.Fixtures[1].Stand.position, aim: cashier);
            Add("romper el vidrio", (s, t) => S().Fixtures[1].Opened || t > 9f, (s, t) => Face(P(0.5f, 2.0f)), option: 0);
            Pause(0.6f);
            MoveItem("celular a la mochila", () => Shelf(1), "Celular usado", Bag, 3, 0);
            MoveItem("otro celular", () => Shelf(1), "Celular usado", Bag, 4, 0);
            MoveItem("auriculares", () => Shelf(1), "Auriculares inalámbricos", Bag, 2, 2);
            if (famous) MoveItem("el extra por la fama", () => Shelf(1), Bonus, Bag, 4, 2);
            Press("cerrar la vitrina", "Cerrar");
            Walk("ir a la otra vitrina", site.Fixtures[2].Stand.position);
            Add("romper el otro vidrio", (s, t) => S().Fixtures[2].Opened || t > 9f, (s, t) => Face(P(0.5f, 3.9f)), option: 0);
            Pause(0.6f);
            MoveItem("reloj", () => Shelf(2), "Reloj de pulsera", Bag, 3, 2);
            if (!famous) MoveItem("encendedor", () => Shelf(2), "Encendedor de colección", Bag, 4, 2);
            Pause(0.8f);
            Press("cerrar (el otro encendedor queda)", "Cerrar");
            Walk("rodear el mostrador", P(5.8f, 3.9f));
            Walk("subir", P(5.8f, 5.8f));
            Walk("detrás del mostrador", P(3.6f, 6.6f));
            Walk("ir a la puerta del depósito", P(1.5f, 7.2f));
            Walk("entrar al depósito", P(1.35f, 8.7f));
            Add("apuntar al encargado", (s, t) => S().Employees[1].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(manager));
            Walk("ir al gabinete", site.Fixtures[3].Stand.position, aim: manager);
            Add("revisar el gabinete", (s, t) => S().Fixtures[3].Opened || t > 8f, (s, t) => Face(P(0.4f, 9.6f)), option: 0);
            Pause(0.6f);
            MoveItem("notebook (lo más grande primero)", () => Shelf(3), "Notebook", Bag, 0, 0);
            MoveItem("tarjetas: la mochila queda llena", () => Shelf(3), "Tarjetas de recarga", Bag, 0, 2);
            Pause(1.0f);
            Press("cerrar el gabinete", "Cerrar");
            Walk("salir del depósito", P(1.5f, 7.2f), sprint: true);
            Walk("detrás del mostrador", P(3.6f, 6.6f), sprint: true);
            Walk("rodear", P(5.8f, 5.8f), sprint: true);
            Walk("bajar", P(5.8f, 3.9f), sprint: true);
            Walk("a la puerta", site.FrontDoorInside.position, sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            // Del kiosco a la esquina y por la calle hasta el furgón (estacionado pasando el cruce de abajo).
            Vector3 corner = P(48f, -6.5f);
            Walk("por la vereda hasta la esquina", corner, sprint: true);
            Add("mirar la mochila (Tab)", (s, t) => t >= 3.2f, (s, t) => Look(), begin: () => inventory.DemoBackpack(true));
            Add("cerrar la mochila", (s, t) => t >= 0.4f, (s, t) => Look(), begin: () => inventory.DemoBackpack(false));
            Walk("por la calle hasta el furgón", new Vector3(corner.x, 0f, fence.CounterPosition.z - 2.5f), sprint: true);
            Walk("ponerse frente a la mesa", fence.CounterPosition);
            Add("mirar al reducidor", (s, t) => t >= 1.0f, (s, t) => Face(fence.VanPosition));
            Add("abrir la venta (E)", (s, t) => fence.State.Trading || t > 2f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.OpenOverride = true);
            Pause(0.6f);
            MoveItem("ofrecer la notebook", Bag, "Notebook", Offer, 0, 0);
            MoveItem("ofrecer un celular", Bag, "Celular usado", Offer, 3, 0);
            MoveItem("ofrecer el otro", Bag, "Celular usado", Offer, 4, 0);
            MoveItem("ofrecer el reloj", Bag, "Reloj de pulsera", Offer, 5, 0);
            MoveItem("ofrecer las tarjetas", Bag, "Tarjetas de recarga", Offer, 0, 2);
            MoveItem("ofrecer los auriculares", Bag, "Auriculares inalámbricos", Offer, 2, 2);
            if (famous) MoveItem("ofrecer el extra", Bag, Bonus, Offer, 3, 2);
            else MoveItem("ofrecer el encendedor", Bag, "Encendedor de colección", Offer, 3, 2);
            Pause(1.0f);
            Press("vender", "Vender");
            Pause(0.8f);
            Press("cerrar la venta", "Cerrar");
            Add("ver la plata sobre la mesa", (s, t) => t >= 1.6f, (s, t) => Face(fence.VanPosition));
            Add("juntar la plata (E)", (s, t) => fence.State.TableCash == 0 || t > 8f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.CollectOverride = true);
            Add("final", (s, t) => t >= 4.5f, (s, t) => Face(fence.VanPosition), begin: () => fence.CollectOverride = false);
        }

        /// <summary>Espera a que se revele todo, "Tomar todo", espera a que pase a la mochila y cierra.</summary>
        private void TakeAll(string what)
        {
            Press("tomar todo de " + what, "Tomar todo");
            Press("cerrar " + what, "Cerrar");
        }

        private void Pause(float seconds) => Add("pausa", (s, t) => t >= seconds, (s, t) => Look());

        /// <summary>Paso de la demo: arrastrar un objeto de una grilla a otra (se ve el arrastre en pantalla).</summary>
        private void MoveItem(string name, Func<GridInventory> from, string item, Func<GridInventory> to, int x, int y,
            bool rotated = false) => MoveItem(name, from, () => item, to, x, y, rotated);

        private void MoveItem(string name, Func<GridInventory> from, Func<string> itemName, Func<GridInventory> to, int x, int y,
            bool rotated = false)
        {
            WaitInventory();
            Add(name, (s, t) => t >= 0.2f && !inventory.DemoBusy, (s, t) => Look(), begin: () =>
            {
                GridInventory grid = from();
                string item = itemName();
                GridItem found = null;
                if (grid != null)
                {
                    foreach (GridItem candidate in grid.Items)
                    {
                        if (candidate.Item.Name == item)
                        {
                            found = candidate;
                            break;
                        }
                    }
                }
                if (found != null) inventory.DemoMove(grid, found, to(), x, y, rotated, 1.0f);
                else Debug.LogWarning("[Litoral] Demo: no encontré " + item);
            });
        }

        private void Press(string name, string button)
        {
            WaitInventory();
            Add(name, (s, t) => t >= 0.2f && !inventory.DemoBusy, (s, t) => Look(), begin: () => inventory.DemoPress(button));
        }

        /// <summary>Espera a que la ventana esté libre (revelado, fila o arrastre en curso) antes de tocarla.</summary>
        private void WaitInventory() => Add("esperar", (s, t) => t >= 0.1f && !inventory.DemoBusy, (s, t) => Look());

        private void Walk(string name, Vector3 target, bool sprint = false, Vector3? aim = null, Func<bool> until = null) =>
            Add(name, (s, t) => Reached(s, target) || (until != null && until()) || t > 25f,
                (s, t) => GoTo(s, target, sprint, aim));

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool holdMask = false, int option = -1, Action begin = null) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask, Option = option, Begin = begin });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return Look();

            Step step = steps[stepIndex];
            if (!step.Begun)
            {
                step.Begun = true;
                step.Begin?.Invoke();
            }
            roles.ForceHoldMask = step.HoldMask;
            heist.HeldOverride = step.Option;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo golpe: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s " +
                    $"(alarma {heist.State.Alarm}, policía {heist.State.Police}, encima {heist.Bag.TotalValue})");
                stepIndex++;
                stepTime = 0f;
                roles.ForceHoldMask = false;
                heist.HeldOverride = -1;
                if (stepIndex >= steps.Count) finished = true;
            }
            return input;
        }

        private void LateUpdate()
        {
            shoulderCamera.Yaw = yaw;
            shoulderCamera.Pitch = pitch;
        }

        private IEnumerator Record()
        {
            int frameIndex = 0;
            while (!finished && frameIndex < MaxFrames)
            {
                yield return new WaitForEndOfFrame();
                if (Time.frameCount < WarmupFrames) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frameIndex:D5}.jpg"), shot.EncodeToJPG(90));
                Destroy(shot);
                frameIndex++;
            }
            Debug.Log($"[Litoral] Demo del golpe grabada: {frameIndex} cuadros en {folder}; resultado {heist.State.Outcome}, encima {heist.Bag.TotalValue}");
            CommandLine.Quit();
        }

        private static bool Reached(CharacterState s, Vector3 target)
        {
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            return dx * dx + dz * dz <= Arrive * Arrive;
        }

        private static float Heading(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        private CharacterInput Face(Vector3 target)
        {
            Vector3 position = character.State.Position.ToUnity();
            yaw = Mathf.MoveTowardsAngle(yaw, Heading(position, target), 200f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 10f, 10f / FramesPerSecond);
            return Look();
        }

        private CharacterInput Aim(Vector3 target)
        {
            CharacterInput input = Face(target);
            input.Aim = true;
            return input;
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target, bool sprint, Vector3? aim)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            if (aim.HasValue) Face(aim.Value);
            else yaw = Mathf.MoveTowardsAngle(yaw, heading, 260f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 8f, 10f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Sprint = sprint;
            input.Aim = aim.HasValue;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
