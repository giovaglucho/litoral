using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Parador;
using Litoral.Client.Roles;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Missions;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Missions
{
    /// <summary>
    /// H3.2 parte C: la primera misión guiada, "Vida nueva" (GDD §5, sin el paso del auto hasta H4). Mira lo que pasa en el
    /// mundo, se lo pasa a <see cref="MissionSystem"/> en cada tick y dice qué paso toca, hacia dónde y qué le dice Cacho.
    /// Se juega una vez por PC: completada o salteada (Esc → Opciones) no vuelve, salvo que se la empiece de nuevo ahí.
    /// "-sin-mision" la apaga (demos viejas) y "-mision" la fuerza sin tocar lo guardado (demo de la misión).
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class MissionController : MonoBehaviour
    {
        private const string SavedKey = "mision.vidanueva"; // 0 pendiente, 1 completada, 2 salteada

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private ParadorController parador;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private FenceController fence;

        private static readonly string[] Labels =
        {
            "Hablá con Cacho, el dueño",
            "Salí a la Ciudad por la ruta",
            "Ponete el pasamontañas",
            "Pasá un objeto valioso de un mueble a la mochila",
            "Vendéselo al reducidor",
            "Juntá la plata de la mesa",
            "Volvé al Parador",
        };

        private bool forced;
        private bool talked, arrivedCity, sold, collected;

        public MissionState State { get; private set; }
        public bool Active => State != null && State.Active;
        public string Title => "VIDA NUEVA";
        public int StepCount => State.Goals.Count;

        /// <summary>Cuándo se tildó cada paso (para que la tilde destelle).</summary>
        public float[] TickedAt { get; private set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        public string Label(int index) => Labels[(int)State.Goals[index]];

        private void Awake()
        {
            State = MissionSystem.NewLifeMission();
            TickedAt = new float[State.Goals.Count];
            for (int i = 0; i < TickedAt.Length; i++) TickedAt[i] = -100f;
            forced = CommandLine.Has("-mision");
            // F2: en la partida en red la misión guiada todavía no corre (llega con el guardado por jugador, F4).
            bool online = CommandLine.Has("-conectar") || CommandLine.Has("-entrar") || CommandLine.Has("-servidor");
            if (!forced && (CommandLine.Has("-sin-mision") || online || PlayerPrefs.GetInt(SavedKey, 0) != 0)) State = Silent(State);
        }

        private static MissionState Silent(MissionState state)
        {
            MissionSystem.Skip(state);
            state.Events.Clear();
            return state;
        }

        private void OnEnable()
        {
            runner.Ticked += OnTick;
            parador.Talked += OnTalked;
            parador.Arrived += OnArrived;
            fence.Happened += OnFence;
        }

        private void OnDisable()
        {
            runner.Ticked -= OnTick;
            parador.Talked -= OnTalked;
            parador.Arrived -= OnArrived;
            fence.Happened -= OnFence;
        }

        private void OnTalked() => talked = true;

        private void OnArrived(TravelDestination destination)
        {
            if (destination == TravelDestination.Ciudad) arrivedCity = true;
        }

        private void OnFence(FenceEvent e)
        {
            if (e == FenceEvent.Sold) sold = true;
            else if (e == FenceEvent.Collected) collected = true;
        }

        private void OnTick(float deltaTime)
        {
            var facts = new MissionFacts
            {
                TalkedToOwner = talked,
                ReachedCity = arrivedCity || monitor.InCity,
                Masked = roles.Role != null && roles.Role.IsRobber,
                LootInBag = HasLoot(),
                Sold = sold,
                CashCollected = collected,
                AtRefuge = parador.InParador && !parador.Travel.Active,
            };
            talked = arrivedCity = sold = collected = false;
            int before = State.Step;
            MissionSystem.Tick(State, facts);
            foreach (MissionEvent e in State.Events)
            {
                if (e == MissionEvent.StepCompleted)
                {
                    TickedAt[before] = Time.time;
                    Debug.Log($"[Litoral] Misión: tilde \"{Labels[(int)State.Goals[before]]}\" a los {Time.time:0.0} s");
                    parador.Click();
                }
                else if (e == MissionEvent.Completed)
                {
                    Save(1);
                    Say("VIDA NUEVA · COMPLETADA", "Cacho te espera en la barra: guardá la plata en el escondite o gastala en el mercado negro (rueda para elegir, E para usar).");
                    Debug.Log($"[Litoral] Misión: completada a los {Time.time:0.0} s");
                }
            }
        }

        private bool HasLoot()
        {
            if (heist == null || heist.Bag == null) return false;
            foreach (GridItem item in heist.Bag.Grid.Items)
            {
                if (!item.Item.IsCash) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ opciones

        /// <summary>Esc → Opciones: saltear la misión.</summary>
        public void Skip()
        {
            if (!Active) return;
            MissionSystem.Skip(State);
            Save(2);
            Say("MISIÓN SALTEADA", "Se puede volver a empezar desde Esc → Opciones.");
        }

        /// <summary>Esc → Opciones: empezarla de nuevo desde el primer paso.</summary>
        public void Restart()
        {
            MissionSystem.Restart(State);
            for (int i = 0; i < TickedAt.Length; i++) TickedAt[i] = -100f;
            Save(0);
            Say("VIDA NUEVA", "Arranca la misión guiada: primero, hablá con Cacho en la barra del Parador.");
        }

        private void Save(int value)
        {
            if (forced) return; // la demo no toca lo guardado
            PlayerPrefs.SetInt(SavedKey, value);
            PlayerPrefs.Save();
        }

        private void Say(string title, string text)
        {
            MessageTitle = title;
            MessageText = text;
            MessageTime = Time.time;
        }

        // ------------------------------------------------------------------ qué hacer y hacia dónde

        /// <summary>Cómo cumplir el paso actual, en una línea.</summary>
        public string Hint()
        {
            switch (State.Current)
            {
                case MissionGoal.TalkToOwner:
                    return parador.InParador ? "Cacho está en la barra del bar: acercate y tocá H." : "Volvé al Parador: tocá 1 en la punta del Puente.";
                case MissionGoal.GoToCity:
                    return parador.InParador ? "Salí por el arco a la ruta y elegí La Ciudad (1)." : "Cruzá el Puente para entrar a la Ciudad.";
                case MissionGoal.PutOnMask:
                    return parador.InParador ? "Acá no se puede: primero salí a la Ciudad." : "Mantené P, quieto. Desde ahí sos ladrón: la policía te puede buscar.";
                case MissionGoal.TakeLoot:
                    return "En el kiosco de la peatonal: apuntale al cajero (clic derecho), abrí una vitrina (E) y pasá algo a la mochila.";
                case MissionGoal.SellToFence:
                    return "Seguí el rumbo hasta el furgón: E abre la venta, pasá lo robado y tocá Vender.";
                case MissionGoal.CollectCash:
                    return "Quedate quieto frente a la mesa del reducidor y mantené E.";
                case MissionGoal.ReturnToRefuge:
                    return monitor.InCity ? "Salí de la Ciudad por el Puente y elegí el Parador (1)." : "En la punta del Puente, tocá 1 para ir al Parador.";
                default:
                    return null;
            }
        }

        /// <summary>A dónde apunta el rumbo para el paso actual (si hay un lugar claro).</summary>
        public bool Target(out Vector3 target, out string name)
        {
            target = default;
            name = null;
            switch (State.Current)
            {
                case MissionGoal.TalkToOwner:
                    if (!parador.InParador) return false;
                    target = parador.CachoPosition;
                    name = "Cacho";
                    return true;
                case MissionGoal.GoToCity:
                    if (!parador.InParador) return false;
                    target = parador.ExitCenter;
                    name = "la ruta";
                    return true;
                case MissionGoal.PutOnMask:
                case MissionGoal.TakeLoot:
                    if (!monitor.InCity || heist == null || heist.State == null || heist.State.Started) return false;
                    target = heist.Layout.FrontDoorOutside.ToUnity();
                    name = "kiosco";
                    return true;
                case MissionGoal.SellToFence:
                case MissionGoal.CollectCash:
                    if (parador.InParador) return false;
                    target = fence.VanPosition;
                    name = "reducidor";
                    return true;
                case MissionGoal.ReturnToRefuge:
                    if (parador.InParador) return false;
                    target = parador.PassPosition;
                    name = "el Puente";
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Lo que dice Cacho cuando le hablás (H).</summary>
        public string OwnerLine()
        {
            if (State.Current == MissionGoal.TalkToOwner)
                return "«Así que querés empezar de cero. Arrancá por algo chico: el kiosco de la peatonal nunca tiene a nadie mirando. " +
                       "Ponete el pasamontañas recién en la Ciudad, llenate la mochila y vendéselo al reducidor del furgón. " +
                       "Después volvé, que yo te guardo la plata.»";
            if (State.Completed && heist != null && heist.Bag != null && heist.Bag.Cash > 0)
                return "«Bien ahí, te salió redondo. Esa plata guardala en el escondite: lo que está acá no te lo saca la policía. " +
                       "Lavarla, en tu casa, cuando tengas una. Y si querés equipo, pedímelo en el mercado negro.»";
            if (Active)
                return "«Ya sabés: el kiosco de la peatonal, el reducidor y de vuelta para acá. No te hagas el vivo con la policía.»";
            return null;
        }
    }
}
