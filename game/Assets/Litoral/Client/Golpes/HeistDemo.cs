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
    /// Con "-reducidor" abre las vitrinas y el
    /// gabinete en silencio, pasa a la mochila lo que entra (no entra todo), se escapa, camina hasta el furgón del
    /// reducidor, le vende todo y junta la plata de la mesa.
    /// Con "-reducidor -fama-puntos N -semilla 1" (H2.5) sube de fama en el camino y la primera vitrina trae un extra.
    /// Las variantes con la policía IA ("-arresto", "-policia", "-rendicion") salieron en F2: vuelven con un policía
    /// títere cuando haya policías jugadores (F3).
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

        /// <summary>
        /// F2 parte C: con "-titere golpe" la demo es un títere de la partida en red: espera a entrar, viaja al kiosco
        /// (el servidor tiene que tener "-viajes-libres") y da el golpe con los controles de siempre, sin grabar cuadros.
        /// </summary>
        private bool puppet;

        private void Awake()
        {
            folder = CommandLine.Get("-demo-golpe");
            string script = CommandLine.Get("-titere");
            puppet = script == "golpe" || script == "mirar" || script == "alarma" || script == "fuga";
            bool watcher = CommandLine.Get("-titere") == "mirar";
            if (folder == null && !puppet)
            {
                enabled = false;
                return;
            }

            if (!puppet)
            {
                Directory.CreateDirectory(folder);
                Time.captureFramerate = FramesPerSecond;
                QualitySettings.vSyncCount = 0;
            }
            shoulderCamera.ExternalControl = true;
            frame = site.transform.parent;
            if (watcher)
            {
                // "-titere mirar": un vecino que entra al salón y se queda junto a la puerta mirando la caja (ve el golpe de otro).
                BuildPuppetStart(P(-5f, -6.5f), site.FrontDoorOutside.position);
                Walk("ir a la puerta", site.FrontDoorOutside.position);
                Walk("entrar al salón", site.FrontDoorInside.position);
                Add("mirar el golpe", (s, t) => false, (s, t) => Face(P(4f, 5.5f)));
                return;
            }
            if (puppet) BuildPuppetStart(P(-7f, -1.6f), P(6.5f, -1.2f));
            if (script == "alarma")
            {
                BuildAlarmSteps();
                return;
            }
            if (script == "fuga")
            {
                BuildChaseSteps(CommandLine.Has("-fuga-escapa"));
                return;
            }
            if (CommandLine.Has("-ganzua")) BuildLockpickSteps();
            else if (CommandLine.Has("-plata")) BuildCashFenceSteps();
            else if (CommandLine.Has("-reducidor")) BuildFenceSteps();
            else BuildSteps();
        }

        /// <summary>
        /// El títere en red: espera la bienvenida del servidor y recién ahí viaja a la vereda del kiosco. F3 parte E: con
        /// "-grupo-golpe N" espera ahí (acepta las invitaciones) hasta estar en un grupo de N antes de empezar.
        /// </summary>
        private void BuildPuppetStart(Vector3 start, Vector3 facing)
        {
            Add("entrar a la partida", (s, t) => (Litoral.Client.Red.NetClientHost.Instance != null && Litoral.Client.Red.NetClientHost.Instance.Joined && t > 2f) || t > 60f,
                (s, t) => Look());
            Add("viajar a la vereda del kiosco", (s, t) => t >= 1f, (s, t) => Look(), begin: () =>
            {
                yaw = Heading(start, facing);
                character.Teleport(start, yaw);
                monitor.Teleport(start);
            });
            if (!int.TryParse(CommandLine.Get("-grupo-golpe"), out int group) || group < 2) return;
            Add($"esperar al grupo de {group}", (s, t) =>
            {
                Litoral.Net.CrewView crew = Litoral.Client.Red.CrewController.Instance != null ? Litoral.Client.Red.CrewController.Instance.View : null;
                return (crew != null && crew.GroupSize >= group && t > 1.5f) || t > 40f;
            }, (s, t) => Look());
        }

        /// <summary>F3 parte E: dónde espera el títere del golpe (para que los otros títeres se pongan al lado: "ir=kiosco:a,b").</summary>
        /// (Lo usan las otras ventanas, donde esta demo está apagada: se calcula con el local, no con lo que arma Awake.)
        public Vector3 PuppetSidewalk(float back, float out_) => site.transform.parent.TransformPoint(new Vector3(-7f - back, 0f, -1.6f - out_));

        /// <summary>F3 parte F: si un punto está en la vereda frente al kiosco (afuera, sin contar el pasillo del costado).</summary>
        public bool OutFront(Vector3 point)
        {
            Vector3 local = site.transform.parent.InverseTransformPoint(point);
            return local.z < -0.5f && local.x < 7.5f;
        }

        /// <summary>Hacia dónde mira el que espera en la vereda (el kiosco).</summary>
        public Vector3 ShopFront => site.transform.parent.TransformPoint(new Vector3(6.5f, 0f, -1.2f));

        private void Start()
        {
            if (puppet) return; // en red el que maneja al jugador es NetClientHost (con esta demo como títere)
            Vector3 start = P(-7f, -1.6f);
            yaw = Heading(start, P(6.5f, -1.2f));
            character.Teleport(start, yaw);
            monitor.Teleport(start);
            character.SetInputSource(this);
            // Sesión 19: "-ganzua" arranca con la mochila mediana comprada (6 × 4) y 3 ganzúas.
            if (CommandLine.Has("-ganzua")) heist.Bag.Upgrade(6, 4);
            if (CommandLine.Has("-ganzua")) heist.Bag.Grid.Add(new LootItem(LootItem.LockpickName, 50, 1, 1, ItemRarity.Common, 20), 3);
            if (CommandLine.Has("-plata")) FillForCashDemo(heist.Bag.Grid);
            StartCoroutine(Record());
        }

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro).</summary>
        private Vector3 P(float x, float y) => frame.TransformPoint(new Vector3(x, 0f, y));

        /// <summary>
        /// F3 parte B ("-titere alarma"): un ladrón apurado que fuerza la puerta de servicio sin tocar el panel; la alarma
        /// suena, el golpe queda denunciado y se va. Sirve para ver la marca de alarma en el mapa de la policía.
        /// </summary>
        private void BuildAlarmSteps()
        {
            HeistState S() => heist.State;
            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Look(), holdMask: true);
            Walk("ir al pasillo", P(8.45f, -0.9f));
            Walk("ir a la puerta de servicio", site.ServiceDoorOutside.position);
            Add("forzar la puerta", (s, t) => S().ServiceDoor == DoorState.Open || t > 6f, (s, t) => Face(P(7.1f, 11.1f)), option: 0);
            Add("esperar que suene", (s, t) => S().Police != PoliceState.None || t > 60f, (s, t) => Face(P(7.1f, 11.1f)));
            Walk("irse por el pasillo", P(8.45f, -0.9f));
            Walk("alejarse", P(-30f, -1.6f));
            Add("quedarse", (s, t) => false, (s, t) => Look());
        }

        /// <summary>
        /// F3 parte F ("-titere fuga"): golpe con la alarma sonando (fuerza la puerta de servicio sin tocar el panel), roba
        /// la caja y la vitrina y se va trotando por la vereda. Cuando el policía le grita "¡rendite!" se rinde (mantiene X)
        /// y, esposado, ofrece una coima de $ 20.000; con "-fuga-escapa" no se rinde: sale corriendo y se escapa.
        /// </summary>
        private void BuildChaseSteps(bool escape)
        {
            HeistState S() => heist.State;
            Vector3 cashier = site.Employees[0].Spot.position;
            Litoral.Net.ArrestView Arrest() => Litoral.Client.Red.NetClientHost.Instance != null ? Litoral.Client.Red.NetClientHost.Instance.Arrest : null;
            bool Ordered() => Arrest() != null && Arrest().OrderedBy != 0;
            Litoral.Client.Custody.CustodyController Custody() => custody != null ? custody : custody = FindAnyObjectByType<Litoral.Client.Custody.CustodyController>();

            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Face(P(6.5f, 0f)), holdMask: true);
            Walk("ir al pasillo", P(8.45f, -0.9f));
            Walk("ir a la puerta de servicio", site.ServiceDoorOutside.position);
            Add("forzar la puerta (sin tocar el panel)", (s, t) => S().ServiceDoor == DoorState.Open || t > 6f, (s, t) => Face(P(7.1f, 11.1f)), option: 0);
            Add("pausa", (s, t) => t >= 0.8f, (s, t) => Face(P(6f, 11.1f)));
            Walk("entrar al depósito", P(5.6f, 11.3f));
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
            Walk("ir a la puerta", site.FrontDoorInside.position);
            Walk("salir", site.FrontDoorOutside.position);
            Walk("irse trotando por la vereda", P(-62f, -1.6f), until: Ordered);
            if (escape)
            {
                Walk("no se rinde: sale corriendo", P(-62f, -1.6f), sprint: true);
                Walk("seguir corriendo", P(-110f, -1.6f), sprint: true);
                Add("final", (s, t) => false, (s, t) => Look());
                return;
            }
            Add("rendirse (mantiene X)", (s, t) =>
            {
                Litoral.Net.ArrestView a = Arrest();
                return (a != null && (a.Status == Litoral.Simulation.Custody.CustodyStatus.Cuffed || a.Status == Litoral.Simulation.Custody.CustodyStatus.Detained)) || t > 30f;
            }, (s, t) => Look(), begin: () => Custody().DemoHoldSurrender = true);
            Add("esposado", (s, t) => t >= 1.5f, (s, t) => Look(), begin: () => Custody().DemoHoldSurrender = false);
            Add("ofrecer una coima de $ 20.000", (s, t) => t >= 0.5f, (s, t) => Look(), begin: () =>
            {
                if (Litoral.Client.Police.ArrestController.Instance != null) Litoral.Client.Police.ArrestController.Instance.PuppetBribe = "20000";
            });
            Add("esperar", (s, t) => false, (s, t) => Look());
        }

        private void BuildSteps()
        {
            HeistState S() => heist.State;
            Vector3 panel = site.Panel.position;
            Vector3 manager = site.Employees[1].Spot.position;
            Vector3 cashier = site.Employees[0].Spot.position;

            Walk("llegar al panel como vecino", panel);
            Add("ver que no se puede", (s, t) => t >= 2.2f, (s, t) => Face(P(6.5f, 0f)), option: 0);
            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Face(P(6.5f, 0f)), holdMask: true);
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

        /// <summary>
        /// Variante "-ganzua" (sesión 19): con la mochila mediana y 3 ganzúas. Abre la puerta de servicio y la caja con
        /// ganzúa (sin ruido, 3,1 s, gasta una cada vez); la vitrina solo se rompe y salta la alarma. Sale y se aleja.
        /// </summary>
        private void BuildLockpickSteps()
        {
            HeistState S() => heist.State;
            Vector3 manager = site.Employees[1].Spot.position;
            Vector3 cashier = site.Employees[0].Spot.position;
            Add("mirar la mochila", (s, t) => t >= 3.2f, (s, t) => Face(P(5.2f, 0f)), begin: () => inventory.DemoBackpack(true));
            Add("cerrar la mochila", (s, t) => t >= 0.5f, (s, t) => Face(P(5.2f, 0f)), begin: () => inventory.DemoBackpack(false));
            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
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
            Walk("alejarse", P(-30f, -6f), sprint: true);
            Add("final", (s, t) => t >= 2f, (s, t) => Look());
        }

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
            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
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

            Add("ponerse el pasamontañas", (s, t) => Robber() || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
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

        /// <summary>Ya es ladrón: en red, cuando lo confirma el servidor (la ventana lo adelanta).</summary>
        private bool Robber() => puppet ? Litoral.Client.Red.NetClientHost.Instance != null && Litoral.Client.Red.NetClientHost.Instance.ServerRobber
            : roles.Role.IsRobber;

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
