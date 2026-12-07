using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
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
    /// van a los avisos, persiguen y esposan. El arresto (cualquiera sea el motivo) se maneja acá: el ladrón
    /// queda esposado unos segundos, pierde la mochila y la fama, y reaparece en el Puente (provisorio hasta H2.7).
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class PoliceController : MonoBehaviour
    {
        private const float ArrestHoldSeconds = 4f;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private FameController fame;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PoliceSettings settings;
        [SerializeField] private MovementSettings movementSettings;
        [Tooltip("Puerta de la comisaría: de ahí salen los policías")]
        [SerializeField] private Transform station;
        [Tooltip("Dónde reaparece el ladrón arrestado (por ahora, en el Puente del lado del Cordón)")]
        [SerializeField] private Transform releasePoint;
        [SerializeField] private float releaseYaw = 270f;
        [SerializeField] private HandsUpPose playerHands;
        [SerializeField] private NpcCharacter[] officers;
        [SerializeField] private CharacterController[] officerBodies;
        [SerializeField] private AudioSource sirenSource;

        private PoliceTuning tuning;
        private MovementTuning officerTuning;
        private PoliceWorld world;
        private readonly List<ICharacterCollision> collisions = new List<ICharacterCollision>();
        private float arrestedAt = -1f;
        private Vector3 parking;
        private bool debugLog;
        private float nextLog;

        public PoliceForce Force { get; private set; }
        public PoliceTuning Tuning => tuning;
        public NpcCharacter[] Officers => officers;
        /// <summary>Esposado: el jugador no se puede mover ni robar.</summary>
        public bool Cuffed => arrestedAt >= 0f;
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
            PoliceSystem.Report(Force, where, world, tuning, fame.PoliceResponseFactor);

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
            arrestedAt = Time.time;
            keyboard.Frozen = true;
            playerHands.Raised = true;
            int lost = heist.RobberArrested();
            fame.Arrested();
            Say("¡TE ESPOSARON!", lost > 0
                ? $"Perdiste todo lo que llevabas encima: {ShopHeistController.Money(lost)}."
                : "No llevabas nada encima.", false);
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
            if (arrestedAt >= 0f && Time.time - arrestedAt >= ArrestHoldSeconds) Release();
            UpdateSiren();
        }

        /// <summary>Por ahora el arrestado reaparece en el Puente, del lado del Cordón (el parte y el refugio llegan en H2.7).</summary>
        private void Release()
        {
            arrestedAt = -1f;
            playerHands.Raised = false;
            keyboard.Frozen = false;
            player.Teleport(releasePoint.position, releaseYaw);
            monitor.Teleport(releasePoint.position);
            Say("QUEDASTE LIBRE", "Por ahora reaparecés en el Puente, del lado del Cordón: sin mochila y ya no sos ladrón.", false);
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
