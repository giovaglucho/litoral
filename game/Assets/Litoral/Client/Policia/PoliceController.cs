using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Fame;
using Litoral.Client.Heists;
using Litoral.Client.Robo;
using Litoral.Client.Roles;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// H2.6: corre la policía IA (<see cref="PoliceSystem"/>) en cada tick y la muestra: policías que patrullan,
    /// van a los avisos, persiguen y esposan. Cuando lo esposan avisa a <see cref="CustodyController"/>
    /// (parte, pérdida de la mochila y reaparición).
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class PoliceController : MonoBehaviour
    {
        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private FameController fame;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PoliceSettings settings;
        [SerializeField] private MovementSettings movementSettings;
        [Tooltip("Puerta de la comisaría: de ahí salen los policías")]
        [SerializeField] private Transform station;
        [SerializeField] private CustodyController custody;
        [SerializeField] private NpcCharacter[] officers;
        [SerializeField] private CharacterController[] officerBodies;
        [SerializeField] private AudioSource sirenSource;

        private PoliceTuning tuning;
        private MovementTuning officerTuning;
        private PoliceWorld world;
        private readonly List<ICharacterCollision> collisions = new List<ICharacterCollision>();
        private Vector3 parking;
        private bool debugLog;
        private float nextLog;

        public PoliceForce Force { get; private set; }
        public PoliceTuning Tuning => tuning;
        public NpcCharacter[] Officers => officers;
        /// <summary>Esposado: el jugador no se puede mover ni robar.</summary>
        public bool Cuffed => custody != null && custody.State != null && custody.State.InReport;
        public bool OnTail => Force != null && Force.Hunting;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        private void Awake()
        {
            tuning = settings.ToTuning();
            officerTuning = movementSettings.ToTuning();
            officerTuning.SprintSpeed = settings.SprintSpeed;
            int seed = int.TryParse(CommandLine.Get("-semilla-policia"), out int fixedSeed) ? fixedSeed : System.Environment.TickCount;
            StreetGraph streets = StreetGraph.Grid(settings.StreetXs, settings.StreetZs, 0f);
            // La subida al Puente (para ir a cortar el Paso por las calles): de la esquina de la Costanera al Puente.
            int corner = streets.Nearest(settings.BridgeFoot.ToSimulation());
            int foot = streets.Add(settings.BridgeFoot.ToSimulation());
            int block = streets.Add(settings.BlockadePoint.ToSimulation());
            streets.Link(corner, foot);
            streets.Link(foot, block);
            world = new PoliceWorld(streets, new UnitySightLine());
            int count = Mathf.Min(officers.Length, officerBodies.Length);
            Force = new PoliceForce(count, station.position.ToSimulation(), seed);
            parking = station.position + Vector3.down * 60f;
            for (int i = 0; i < count; i++)
            {
                officers[i].Setup(runner, officerTuning);
                collisions.Add(new UnityCharacterCollision(officerBodies[i]));
                Park(i);
            }
            sirenSource.clip = ProceduralSounds.Siren();
            debugLog = CommandLine.Has("-registro-policia");
        }

        private void Start()
        {
            // El kiosco: la policía sabe entrar por su puerta.
            world.Buildings.Add(new PoliceBuilding(heist.Layout.IsInside, heist.Layout.FrontDoorOutside, heist.Layout.FrontDoorInside));
            if (!CommandLine.Has("-sin-policia")) PoliceSystem.Populate(Force, world, tuning, fame.State.Level);
            foreach (PoliceEvent e in Force.Events) OnEvent(e);
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        /// <summary>Un golpe fue denunciado: la policía va al lugar.</summary>
        public void Report(Litoral.Simulation.Mathematics.Vec3 where) =>
            PoliceSystem.Report(Force, where, world, tuning, fame.PoliceResponseFactor, settings.BlockadePoint.ToSimulation());

        /// <summary>Demo grabada: pone al del cerco directamente en el Paso (sin esperar que llegue corriendo).</summary>
        public void DemoPlaceBlocker()
        {
            int i = Blocker;
            if (i < 0) return;
            Vector3 p = settings.BlockadePoint;
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f)) p.y = hit.point.y + 0.05f;
            Force.Officers[i].Body.Position = p.ToSimulation();
            Force.Officers[i].Body.Velocity = Litoral.Simulation.Mathematics.Vec3.Zero;
            ((UnityCharacterCollision)collisions[i]).Teleport(p);
            officers[i].Snap();
            officers[i].AfterTick(Force.Officers[i].Body);
        }

        /// <summary>El del cerco (o -1).</summary>
        public int Blocker
        {
            get
            {
                if (Force == null || !Force.BlockadeActive) return -1;
                for (int i = 0; i < Force.Officers.Length; i++) if (Force.Officers[i].Blockade && Force.Officers[i].OnDuty) return i;
                return -1;
            }
        }

        public void CloseIncident() => PoliceSystem.CloseIncident(Force);

        private void OnTick(float deltaTime)
        {
            if (CommandLine.Has("-sin-policia")) return;
            bool isRobber = roles.Role != null && roles.Role.IsRobber && !Cuffed;
            for (int i = 0; i < Force.Officers.Length; i++)
            {
                if (Force.Officers[i].OnDuty) officers[i].BeforeTick();
            }
            PoliceSystem.Tick(Force, player.State, isRobber, world, tuning, officerTuning, collisions, fame.State.Level, deltaTime);
            foreach (PoliceEvent e in Force.Events) OnEvent(e);
            for (int i = 0; i < Force.Officers.Length; i++)
            {
                if (Force.Officers[i].OnDuty) officers[i].AfterTick(Force.Officers[i].Body);
            }
        }

        private void OnEvent(PoliceEvent e)
        {
            if (e.Kind != PoliceEventKind.OnDuty && e.Kind != PoliceEventKind.OffDuty || Time.frameCount > 2)
                Debug.Log($"[Litoral] Policía: {e} a los {Time.time:0.0} s");
            switch (e.Kind)
            {
                case PoliceEventKind.OnDuty:
                    officers[e.Officer].gameObject.SetActive(true);
                    officers[e.Officer].Snap();
                    officers[e.Officer].AfterTick(Force.Officers[e.Officer].Body);
                    break;
                case PoliceEventKind.OffDuty:
                    Park(e.Officer);
                    break;
                case PoliceEventKind.Arrived:
                    heist.PoliceArrived();
                    break;
                case PoliceEventKind.Spotted:
                    heist.PoliceArrived(announce: false); // si lo están persiguiendo, la policía ya está ahí
                    if (CountChasing() == 1) Say("¡TE VIO LA POLICÍA!", "Cortá la línea de vista: doblá una esquina, metete en algún lado o agachate.", false);
                    break;
                case PoliceEventKind.LostSight:
                    Say("TE PERDIERON DE VISTA", "Te están buscando donde te vieron por última vez. Alejate sin que te vean.", true);
                    break;
                case PoliceEventKind.GaveUp:
                    Say("TE DEJARON DE BUSCAR", "La policía volvió a patrullar.", true);
                    break;
                case PoliceEventKind.Arrested:
                    Arrest();
                    break;
                case PoliceEventKind.Blocking:
                    Say("CERCO EN EL PASO", $"Un policía va a cortar el Paso por {Mathf.RoundToInt(tuning.BlockadeSeconds / 60f)} minutos. El golpe cuenta cuando lo cruzás con vida o vendés lo robado.", false);
                    break;
                case PoliceEventKind.BlockadeOver:
                    Say("SE LEVANTÓ EL CERCO", "El policía dejó el Paso: podés cruzar.", true);
                    break;
            }
        }

        private int CountChasing()
        {
            int count = 0;
            foreach (PoliceOfficer officer in Force.Officers) if (officer.Mode == OfficerMode.Chase) count++;
            return count;
        }

        private void Park(int index)
        {
            officers[index].gameObject.SetActive(false);
            ((UnityCharacterCollision)collisions[index]).Teleport(parking + Vector3.right * (index * 3f));
        }

        private void Arrest()
        {
            custody.Arrested();
        }

        private void Update()
        {
            if (debugLog && Time.time >= nextLog)
            {
                nextLog = Time.time + 5f;
                var line = new System.Text.StringBuilder("[Litoral] Policías:");
                for (int i = 0; i < Force.Officers.Length; i++)
                {
                    PoliceOfficer o = Force.Officers[i];
                    if (o.OnDuty) line.Append($" {i}={o.Mode}@({o.Body.Position.X:0},{o.Body.Position.Y:0.0},{o.Body.Position.Z:0})v{o.Body.HorizontalSpeed:0.0}{(o.Body.Grounded ? "" : "aire")}->({o.Goal.X:0},{o.Goal.Z:0})");
                }
                Debug.Log(line.ToString());
            }
            UpdateSiren();
            UpdateCuffingPose();
        }

        private ActionPose[] poses;

        /// <summary>MB.3: el policía que está esposando al ladrón lo hace con las manos adelante (2,5 s).</summary>
        private void UpdateCuffingPose()
        {
            if (poses == null)
            {
                poses = new ActionPose[officers.Length];
                for (int i = 0; i < officers.Length; i++) poses[i] = new ActionPose(officers[i].GetComponentInChildren<Animator>(), 0f);
            }
            int cuffing = -1;
            if (Force.ArrestProgress > 0f)
            {
                float best = float.PositiveInfinity;
                Vector3 me = player.transform.position;
                for (int i = 0; i < Force.Officers.Length && i < officers.Length; i++)
                {
                    if (Force.Officers[i].Mode != OfficerMode.Chase) continue;
                    float distance = (officers[i].transform.position - me).sqrMagnitude;
                    if (distance < best) { best = distance; cuffing = i; }
                }
            }
            for (int i = 0; i < poses.Length; i++) poses[i].Set(i == cuffing ? ActionPoseKind.Handle : ActionPoseKind.None);
        }

        /// <summary>La sirena suena junto al policía que corre (a un aviso o detrás del ladrón) más cercano.</summary>
        private void UpdateSiren()
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            Vector3 me = player.transform.position;
            for (int i = 0; i < Force.Officers.Length; i++)
            {
                OfficerMode mode = Force.Officers[i].Mode;
                if (mode != OfficerMode.Chase && mode != OfficerMode.Respond) continue;
                float distance = (officers[i].transform.position - me).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            if (nearest < 0)
            {
                if (sirenSource.isPlaying) sirenSource.Stop();
                return;
            }
            sirenSource.transform.position = officers[nearest].transform.position + Vector3.up * 1.6f;
            if (!sirenSource.isPlaying) sirenSource.Play();
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }
    }
}
