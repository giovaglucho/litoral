using System.Collections.Generic;
using System.Globalization;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Client.Interface;
using Litoral.Client.Parador;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// El jugador conectado. Predice su propio movimiento y lo corrige con lo que dice el servidor; a los demás los dibuja un
    /// poco en el pasado, entre dos fotos del servidor, con su nombre y su pasamontañas (F2). Manda también si mantiene la P
    /// y los viajes del Parador, que el servidor valida.
    /// Opciones: "-conectar host:puerto" (entra directo), "-entrar" (pantalla de entrada con nombre y servidor),
    /// "-nombre X", "-titere guion", "-latencia ms" (ida y vuelta simulada), "-perdida %", "-demora-dibujo ms",
    /// "-red-numeros" (recuadro con los números de la red; también F8).
    /// En el log anota cada salto propio y cada salto ajeno visto, con la hora del sistema, para medir la demora.
    /// </summary>
    public sealed class NetClientHost : MonoBehaviour
    {
        private const string NameKey = "Red.Nombre";
        private const string ServerKey = "Red.Servidor";

        private static readonly Color[] Shirts =
        {
            new Color(1f, 1f, 1f), new Color(0.55f, 0.85f, 1.4f), new Color(1.5f, 0.7f, 0.45f), new Color(0.6f, 1.4f, 0.6f),
            new Color(1.4f, 1.3f, 0.4f), new Color(1.3f, 0.6f, 1.3f), new Color(0.5f, 1.3f, 1.3f), new Color(1.4f, 0.5f, 0.6f),
        };

        private sealed class Remote
        {
            public RemoteCharacter View;
            public BalaclavaView Balaclava;
            public bool MaskShown;
            public bool Robber;
            public bool Police;
            public bool UniformShown;
            public HandsUpPose Hands;
            public bool Surrendered;
            public bool Detained;
            public bool Arrested;
            public bool InCity;
            public readonly RemoteBuffer Buffer = new RemoteBuffer();
        }

        /// <summary>F3 parte C: cómo se ve a otro jugador ahora (donde se lo dibuja), para el menú del arresto.</summary>
        public struct RemoteInfo
        {
            public byte Id;
            public Vector3 Position;
            public bool Robber;
            public bool Police;
            public bool Surrendered;
            public bool Detained;
            public bool Arrested;
            public bool InCity;
        }

        private readonly List<RemoteInfo> others = new List<RemoteInfo>();

        /// <summary>F3 parte C: los demás jugadores, donde se los dibuja.</summary>
        public IReadOnlyList<RemoteInfo> Others => others;

        /// <summary>El nombre de un jugador (el que mandó el servidor).</summary>
        public string NameOf(byte id) => client != null ? client.NameOf(id) : "";

        public int RoundTripMs => client != null ? client.RoundTripMs : 0;

        /// <summary>F3 parte C: lo del arresto que dice el servidor (null si no se juega en red).</summary>
        public ArrestView Arrest => client?.Arrest;

        private Litoral.Client.Police.ArrestController arrest;
        private Litoral.Client.Custody.CustodyController custody;

        private readonly Dictionary<byte, Remote> remotes = new Dictionary<byte, Remote>();
        private readonly List<byte> gone = new List<byte>();
        private readonly Dictionary<string, Color> originalColors = new Dictionary<string, Color>();
        private readonly ClientPrediction prediction = new ClientPrediction();
        private readonly ServerClockEstimate serverClock = new ServerClockEstimate();
        private PlayerCharacter player;
        private SimulationRunner runner;
        private ShoulderCamera shoulderCamera;
        private KeyboardMouseInput keyboard;
        private PlayerRoleController roles;
        private ParadorController parador;
        private GameObject modelTemplate;
        private NetClient client;
        private NetInputRecorder recorder;
        private PuppetInput puppet;
        private ControlPlayback playback;
        private bool playbackDone;
        private readonly List<HeistRequest> playbackRequests = new List<HeistRequest>();
        private System.IO.StreamWriter controlLog;
        private string controlLogPath;
        private float controlLogFlush;
        private Litoral.Client.Barrio.PassMonitor monitor;
        private Litoral.Client.Heists.ShopHeistController heist;
        private Litoral.Client.Heists.HeistDemo heistPuppet;
        private ushort requestsSent;
        private ushort requestsAnswered;
        private float requestTime;
        private float tickSeconds;
        private float renderDelay = 0.1f;
        private bool collidePlayers = true;
        private uint crowdView;
        private bool crowdHasView;
        private int lagMs;
        private float lossPercent;
        private int ownJumps;
        private bool replaying;
        private bool hasPendingTeleport;
        private Vector3 pendingTeleport;
        private float pendingTeleportYaw;
        private uint teleportTick;
        private float statsTimer;
        private int statsCount;
        private long lastSent;
        private long lastReceived;
        private float upRate;
        private float downRate;
        private bool showNumbers;
        private GUIStyle numbersStyle;
        private GUIStyle nameStyle;

        // Pantalla de entrada
        private bool lobby;
        private string nameField;
        private string serverField;
        private string lobbyError;
        private float connectStarted = -1f;

        /// <summary>El cliente de red de esta ventana (null si no se juega en red).</summary>
        public static NetClientHost Instance { get; private set; }

        /// <summary>Segundos del servidor que esta ventana estima ahora.</summary>
        public double ServerTime => serverClock.Time;

        /// <summary>F3 parte B: lo que el servidor dice de la policía (null si no se juega en red).</summary>
        public PoliceView Police => client?.Police;

        /// <summary>F3 parte E: la fama, el grupo y la visita que dice el servidor (null si no los lleva o no se juega en red).</summary>
        public CrewView Crew => client?.Crew;

        /// <summary>El número de este jugador (0 antes de entrar).</summary>
        public byte Id => client != null ? client.Id : (byte)0;

        /// <summary>F3 parte E: invitar al grupo, contestar o dejarlo.</summary>
        public void RequestCrew(CrewRequestKind kind, byte target)
        {
            if (client == null) return;
            client.SendCrewRequest(kind, target);
            Debug.Log($"[Red] pedido del grupo: {kind} {target}");
        }

        /// <summary>F3 parte D: el saldo, una oferta de coima o la respuesta.</summary>
        public void RequestArrest(ArrestRequestKind kind, int amount)
        {
            if (client == null) return;
            client.SendArrestRequest(kind, amount);
            if (kind != ArrestRequestKind.Balance) Debug.Log($"[Red] pedido del arresto: {kind} {amount}");
        }

        /// <summary>F3 parte B: pide algo en la mesa de entradas de la comisaría.</summary>
        public void RequestPolice(PoliceRequestKind kind)
        {
            if (client == null) return;
            client.SendPoliceRequest(kind);
            Debug.Log($"[Red] pedido a la mesa de entradas: {kind}");
        }

        /// <summary>El servidor dice que este jugador es ladrón (lo que vale; la ventana lo adelanta).</summary>
        public bool ServerRobber { get; private set; }

        private float roleMismatchSince = -1f;

        /// <summary>Ya entró a la partida (el servidor le dio la bienvenida).</summary>
        public bool Joined => recorder != null && recorder.Enabled;

        /// <summary>Hay un pedido de objetos sin respuesta del servidor (hasta 1 s).</summary>
        public bool WaitingForServer => requestsAnswered != requestsSent && Time.unscaledTime - requestTime < 3f;

        /// <summary>F2 parte C: pide al servidor mover un objeto o cerrar el mueble.</summary>
        public void Request(in HeistRequest request)
        {
            if (client == null) return;
            if (controlLog != null) ControlRecording.WriteRequest(controlLog, request);
            client.SendHeistRequest(request);
            requestsSent++;
            requestTime = Time.unscaledTime;
        }

        private void Awake() => Instance = this;

        private static void DisableOffline<T>() where T : Behaviour
        {
            T component = FindAnyObjectByType<T>();
            if (component != null) component.enabled = false;
        }

        private void OnHeist(LiteNetLib.Utils.NetDataReader reader)
        {
            byte generation = reader.GetByte();
            bool mine = reader.GetBool();
            requestsAnswered = reader.GetUShort();
            if (heist != null) heist.ApplyNet(reader, generation, mine);
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerCharacter>();
            runner = FindAnyObjectByType<SimulationRunner>();
            shoulderCamera = FindAnyObjectByType<ShoulderCamera>();
            keyboard = FindAnyObjectByType<KeyboardMouseInput>();
            roles = FindAnyObjectByType<PlayerRoleController>();
            parador = FindAnyObjectByType<ParadorController>();
            monitor = FindAnyObjectByType<Litoral.Client.Barrio.PassMonitor>();
            modelTemplate = player.GetComponentInChildren<Animator>(true).gameObject;
            foreach (Renderer renderer in modelTemplate.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("Ropa") && renderer.sharedMaterial != null) originalColors[renderer.name] = renderer.sharedMaterial.color;
            }
            tickSeconds = (float)runner.Clock.TickDuration;
            showNumbers = CommandLine.Has("-red-numeros");

            heist = FindAnyObjectByType<Litoral.Client.Heists.ShopHeistController>();
            if (heist != null) heist.NetMirror = true;
            // F2 parte C: la mochila vive en el servidor. Lo que todavía la cambia solo en esta PC (banco, basura,
            // reducidor, mercado y ruleta) queda apagado en red hasta F4, que lo pasa al servidor.
            DisableOffline<Litoral.Client.Banking.BankController>();
            DisableOffline<Litoral.Client.Trash.TrashController>();
            DisableOffline<Litoral.Client.Fencing.FenceController>();
            DisableOffline<MarketController>();
            DisableOffline<RouletteController>();

            ICharacterInputSource source = player.InputSource;
            string script = CommandLine.Get("-titere");
            string scriptText = script != null && System.IO.File.Exists(script) ? System.IO.File.ReadAllText(script) : null;
            if (ControlRecording.IsRecording(scriptText))
            {
                // F2 parte D: el títere repite una grabación de controles.
                ControlRecording recording = ControlRecording.Parse(scriptText);
                playback = new ControlPlayback(recording, System.IO.Path.GetFileNameWithoutExtension(script))
                {
                    Teleport = (position, yaw) =>
                    {
                        player.Teleport(position, yaw);
                        if (monitor != null) monitor.Teleport(position);
                    },
                };
                source = playback;
                shoulderCamera.ExternalControl = true;
                Debug.Log($"[Red] títere que repite la grabación \"{playback.Name}\" ({recording.Entries.Count} controles, {recording.Seconds:0.0} s)");
            }
            else if (script == "golpe" || script == "mirar" || script == "alarma" || script == "fuga")
            {
                // F2 parte C: el títere que roba el kiosco es la demo del golpe, manejando al jugador en red.
                heistPuppet = FindAnyObjectByType<Litoral.Client.Heists.HeistDemo>();
                source = heistPuppet;
                Debug.Log("[Red] títere que da el golpe chico");
            }
            else if (script != null)
            {
                puppet = PuppetInput.Load(script);
                puppet.Condition = PuppetCondition;
                puppet.Target = PuppetTarget;
                source = puppet;
                shoulderCamera.ExternalControl = true;
                Debug.Log($"[Red] títere con el guion \"{puppet.Name}\"");
            }
            if (puppet != null || heistPuppet != null || playback != null)
            {
                // Los títeres no esperan la sincronía vertical (con la pantalla apagada o tapada frena a pocos cuadros por
                // segundo); tope de 60 para no gastar de más.
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
            }
            recorder = new NetInputRecorder(source);
            // F3 parte C: el arresto (en red lo decide el servidor) y, rendido o esposado, quieto como en el servidor.
            custody = FindAnyObjectByType<Litoral.Client.Custody.CustodyController>();
            arrest = gameObject.AddComponent<Litoral.Client.Police.ArrestController>();
            gameObject.AddComponent<Litoral.Client.Police.PassBarrierView>(); // F3 parte D: la barrera del Paso
            gameObject.AddComponent<CrewController>().AutoAccept = heistPuppet != null; // F3 parte E: el grupo y la visita (el títere del golpe acepta solo)
            recorder.Frozen = () => custody != null && custody.State != null && custody.State.Immobile;
            player.SetInputSource(recorder);
            player.Teleported += OnTeleported;

            if (int.TryParse(CommandLine.Get("-demora-dibujo"), out int delayMs)) renderDelay = delayMs / 1000f;
            collidePlayers = !CommandLine.Has("-sin-choques");
            int.TryParse(CommandLine.Get("-latencia"), out lagMs);
            float.TryParse(CommandLine.Get("-perdida"), NumberStyles.Float, CultureInfo.InvariantCulture, out lossPercent);
            runner.Ticked += OnTick;

            // Los títeres no usan ni guardan el nombre de esta PC.
            nameField = CommandLine.Get("-nombre") ?? (puppet != null ? $"Títere {puppet.Name}" : heistPuppet != null ? $"Títere {script}" : playback != null ? $"Títere {playback.Name}" : PlayerPrefs.GetString(NameKey, ""));
            serverField = CommandLine.Get("-conectar") ?? PlayerPrefs.GetString(ServerKey, $"127.0.0.1:{NetProtocol.DefaultPort}");
            lobby = CommandLine.Has("-entrar") && puppet == null && heistPuppet == null && playback == null;
            controlLogPath = CommandLine.Get("-grabar-controles");
            if (lobby) ModalUi.Overlay = true;
            else Connect();
        }

        private void OnDestroy()
        {
            if (runner != null) runner.Ticked -= OnTick;
            if (player != null) player.Teleported -= OnTeleported;
            client?.Dispose();
            if (Instance == this) Instance = null;
            CloseControlLog();
        }

        private void OnApplicationQuit()
        {
            CloseControlLog();
            client?.Dispose();
        }

        private void Connect()
        {
            string[] address = serverField.Trim().Split(':');
            int port = address.Length > 1 && int.TryParse(address[1], out int p) ? p : NetProtocol.DefaultPort;
            string host = address[0].Length > 0 ? address[0] : "127.0.0.1";
            string name = PlayerNames.Clean(nameField);
            if (puppet == null && heistPuppet == null && playback == null)
            {
                PlayerPrefs.SetString(NameKey, name);
                PlayerPrefs.SetString(ServerKey, serverField.Trim());
            }

            client?.Dispose();
            client = new NetClient();
            client.Log += message => Debug.Log($"[Red] {message}");
            client.Welcomed += OnWelcome;
            client.SnapshotReceived += OnSnapshot;
            client.NoticeReceived += NetFeed.Add;
            client.HeistReceived += OnHeist;
            if (lagMs > 0 || lossPercent > 0f)
            {
                client.SetLag(lagMs, lossPercent);
                Debug.Log($"[Red] internet simulada: {lagMs} ms de ida y vuelta, {lossPercent:0.#} % perdido");
            }
            client.Connect(host, port, name);
            connectStarted = Time.unscaledTime;
            lobbyError = null;
        }

        private void OnWelcome(byte id, SpawnPoint spawn)
        {
            requestsSent = requestsAnswered = 0;
            replaying = true; // la bienvenida no es un viaje para mandar
            player.Teleport(spawn.Position.ToUnity(), spawn.Yaw);
            replaying = false;
            shoulderCamera.Yaw = spawn.Yaw;
            puppet?.SetYaw(spawn.Yaw);
            playback?.Begin(spawn.Position.ToUnity(), spawn.Yaw);
            playbackDone = false;
            StartControlLog(spawn);
            prediction.Reset();
            player.Crowd.SelfId = id;
            ownJumps = 0;
            hasPendingTeleport = false;
            recorder.Enabled = true;
            lobby = false;
            ModalUi.Overlay = false;
            NetFeed.Add("En red por ahora: el golpe al kiosco. Banco, basura, reducidor y Cacho llegan en F4.");
            foreach (Renderer renderer in modelTemplate.GetComponentsInChildren<Renderer>(true)) Tint(renderer, id);
        }

        /// <summary>El juego llevó al jugador a otro lugar (un viaje): va en el comando de este tick.</summary>
        private void OnTeleported(Vector3 position, float yaw)
        {
            if (replaying || !recorder.Enabled) return;
            hasPendingTeleport = true;
            pendingTeleport = position;
            pendingTeleportYaw = yaw;
            teleportTick = player.TicksSimulated;
            puppet?.SetYaw(yaw);
        }

        /// <summary>
        /// F3 parte B: lo que el guion del títere pide de la comisaría: ir a la mesa de entradas (a 3 m, mirándola, corrido
        /// a lo largo si dice "comisaria:N") o pedir algo en ella.
        /// </summary>
        /// <summary>
        /// F3 parte F: lo que espera un "hasta=X" del guion: "alarma" (una marca en el mapa de la policía), "vereda" (el ladrón
        /// salió a la vereda del kiosco), "cerca:N" (el
        /// ladrón más cerca a N metros o menos), "rendido", "detenido" (esposado), "coima" (le ofrecen una) y "preso" (ya lo
        /// entregó).
        /// </summary>
        private bool PuppetCondition(string what)
        {
            if (what == "alarma") return client != null && client.Police.Marks.Count > 0;
            if (what == "coima") return client != null && client.Arrest.BribeFrom != 0;
            if (what == "preso")
            {
                foreach (RemoteInfo other in others) if (other.Arrested) return true;
                return false;
            }
            if (!NearestRobber(out RemoteInfo robber, out float distance)) return false;
            if (what.StartsWith("cerca"))
            {
                string[] parts = what.Split(':');
                float within = parts.Length > 1 ? float.Parse(parts[1], CultureInfo.InvariantCulture) : 3f;
                return distance <= within;
            }
            if (what == "vereda")
            {
                var demo = FindAnyObjectByType<Litoral.Client.Heists.HeistDemo>(FindObjectsInactive.Include);
                return demo != null && demo.OutFront(robber.Position);
            }
                        if (what == "rendido") return robber.Surrendered;
            if (what == "detenido") return robber.Detained;
            return false;
        }

        /// <summary>F3 parte F: dónde queda un "hacia=kiosco:a,b" (como "ir=kiosco:a,b", pero yendo) o el ladrón más cerca ("ladron").</summary>
        private Litoral.Simulation.Mathematics.Vec3? PuppetTarget(string what)
        {
            if (what == "ladron") return NearestRobber(out RemoteInfo robber, out _) ? robber.Position.ToSimulation() : null;
            if (what.StartsWith("kiosco"))
            {
                var demo = FindAnyObjectByType<Litoral.Client.Heists.HeistDemo>(FindObjectsInactive.Include);
                if (demo == null) return null;
                string[] parts = what.Split(':');
                string[] numbers = parts.Length > 1 ? parts[1].Split(',') : new string[0];
                float back = numbers.Length > 0 ? float.Parse(numbers[0], CultureInfo.InvariantCulture) : 0f;
                float side = numbers.Length > 1 ? float.Parse(numbers[1], CultureInfo.InvariantCulture) : 0f;
                return demo.PuppetSidewalk(back, side).ToSimulation();
            }
            return null;
        }

        /// <summary>El ladrón (con pasamontañas, en la Ciudad y sin caer preso) más cerca de este jugador.</summary>
        private bool NearestRobber(out RemoteInfo nearest, out float distance)
        {
            nearest = default;
            distance = float.PositiveInfinity;
            Vector3 me = player.State.Position.ToUnity();
            foreach (RemoteInfo other in others)
            {
                if (!other.Robber || other.Arrested || !other.InCity) continue;
                float d = Vector2.Distance(new Vector2(me.x, me.z), new Vector2(other.Position.x, other.Position.z));
                if (d < distance)
                {
                    distance = d;
                    nearest = other;
                }
            }
            return distance < float.PositiveInfinity;
        }

        private void PuppetPolice(string place, string desk)
        {
            Litoral.Client.Police.PoliceDesk station = Litoral.Client.Police.PoliceDesk.Instance;
            if (station == null) return;
            if (place != null && place.StartsWith("kiosco"))
            {
                // F3 parte E: "ir=kiosco:a,b": en la vereda del kiosco, a metros de donde espera el títere del golpe (a hacia
                // atrás por la vereda, b hacia la calle), mirando el kiosco.
                var demo = FindAnyObjectByType<Litoral.Client.Heists.HeistDemo>(FindObjectsInactive.Include);
                if (demo == null) return;
                string[] ab = place.Contains(":") ? place.Split(':')[1].Split(',') : new string[0];
                float back = ab.Length > 0 ? float.Parse(ab[0], CultureInfo.InvariantCulture) : 2f;
                float side = ab.Length > 1 ? float.Parse(ab[1], CultureInfo.InvariantCulture) : 0f;
                Vector3 at = demo.PuppetSidewalk(back, side);
                if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore)) at.y = hit.point.y + 0.05f;
                Vector3 look = demo.ShopFront - at;
                look.y = 0f;
                player.Teleport(at, Quaternion.LookRotation(look).eulerAngles.y);
                monitor?.Teleport(at);
                return;
            }
            if (place != null && place.Contains(","))
            {
                // F3 parte C: "ir=x,z[,rumbo]": a un punto del mapa, parado en el piso.
                string[] xyz = place.Split(',');
                float x = float.Parse(xyz[0], CultureInfo.InvariantCulture);
                float z = float.Parse(xyz[1], CultureInfo.InvariantCulture);
                float yaw = xyz.Length > 2 ? float.Parse(xyz[2], CultureInfo.InvariantCulture) : player.State.FacingYaw;
                Vector3 at = new Vector3(x, player.transform.position.y + 1f, z);
                if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)) at.y = hit.point.y + 0.05f;
                player.Teleport(at, yaw);
                monitor?.Teleport(at);
                return;
            }
            Litoral.Simulation.Police.PassBarrier barrier = Litoral.Client.Police.PassBarrierView.Instance?.Barrier;
            if (place != null && barrier != null && (place == "barrera" || place.StartsWith("paso")))
            {
                // F3 parte D: "ir=barrera" al lado del poste, mirando al Paso; "ir=paso:N" a N m del Paso, del lado de la
                // Ciudad, mirando hacia afuera.
                Vector3 a = barrier.A.ToUnity(), b = barrier.B.ToUnity(), post = barrier.Post.ToUnity();
                Vector3 middle = (a + b) * 0.5f;
                Vector3 outward = middle - post;
                outward.y = 0f;
                Vector3 along = b - a;
                along.y = 0f;
                along.Normalize();
                outward = Vector3.Project(outward, Vector3.Cross(Vector3.up, along)).normalized;
                string[] parts = place.Split(':');
                float meters = parts.Length > 1 ? float.Parse(parts[1], CultureInfo.InvariantCulture) : 4f;
                Vector3 at = place == "barrera" ? post - outward * 0.9f : middle - outward * meters;
                if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore)) at.y = hit.point.y + 0.05f;
                player.Teleport(at, Quaternion.LookRotation(outward).eulerAngles.y);
                monitor?.Teleport(at);
                return;
            }
            if (place != null && place.StartsWith("comisaria"))
            {
                string[] parts = place.Split(':');
                float along = parts.Length > 1 ? float.Parse(parts[1], CultureInfo.InvariantCulture) : 0f;
                Transform point = station.DeskTransform;
                Vector3 at = point.position - point.forward * 3f + point.right * along;
                player.Teleport(at, Quaternion.LookRotation(point.forward).eulerAngles.y);
                monitor?.Teleport(at);
            }
            switch (desk)
            {
                case "anotarse": station.Use(PoliceRequestKind.SignUp); break;
                case "terminar": station.Use(PoliceRequestKind.EndShift); break;
                case "cobrar": station.Use(PoliceRequestKind.Collect); break;
                case "refuerzo": station.Use(PoliceRequestKind.Reinforce); break;
                case "barrera":
                    if (Litoral.Client.Police.PassBarrierView.Instance != null) Litoral.Client.Police.PassBarrierView.Instance.PuppetLower = true;
                    break;
            }
        }

        /// <summary>Después de cada tick del jugador: guarda lo que mandó con el resultado y lo manda.</summary>
        private void OnTick(float deltaTime)
        {
            if (puppet != null && recorder.Enabled)
            {
                roles.ForceHoldMask = puppet.MaskHeld;
                string travel = puppet.TakeTravel();
                if (travel != null && parador != null)
                {
                    parador.StartTravel(travel == "parador" ? Litoral.Simulation.Parador.TravelDestination.Parador
                        : Litoral.Simulation.Parador.TravelDestination.Ciudad);
                }
                PuppetPolice(puppet.TakePlace(), puppet.TakeDesk());
                if (custody != null) custody.DemoHoldSurrender = puppet.SurrenderHeld;
                arrest.PuppetHold = puppet.ArrestHeld;
                if (puppet.TakeOrder()) arrest.PuppetOrder = true;
                string bribe = puppet.TakeBribe();
                if (bribe != null) arrest.PuppetBribe = bribe;
                string crew = puppet.TakeCrew();
                if (crew != null && CrewController.Instance != null) CrewController.Instance.PuppetCommand = crew;
                string map = puppet.TakeMap();
                if (map != null && Litoral.Client.Map.BigMap.Instance != null)
                {
                    if (map == "cerrar") Litoral.Client.Map.BigMap.Instance.Close();
                    else Litoral.Client.Map.BigMap.Instance.Open();
                }
            }
            if (playback != null && recorder.Enabled)
            {
                roles.ForceHoldMask = playback.MaskHeld;
                if (heist != null) heist.HeldOverride = playback.HeldOption;
                if (playback.Finished && !playbackDone)
                {
                    playbackDone = true;
                    Debug.Log($"[Red] terminó la grabación \"{playback.Name}\"");
                }
            }
            if (!recorder.HasCommand) return;
            var command = new PlayerCommand(recorder.Take())
            {
                MaskHeld = roles != null && (roles.ForceHoldMask || (keyboard != null && keyboard.Active && Input.GetKey(PlayerRoleController.MaskKey))),
                HeldOption = (sbyte)(heist != null && !arrest.MenuOpen ? heist.CurrentHeld : -1),
                HasView = crowdHasView,
                ViewTime = crowdView,
                SurrenderHeld = custody != null && custody.HoldingSurrender,
                ArrestHeld = arrest.HeldForCommand,
                OrderPressed = arrest.TakeOrder(),
            };
            if (hasPendingTeleport)
            {
                command.Teleport = true;
                command.TeleportPosition = pendingTeleport.ToSimulation();
                command.TeleportYaw = pendingTeleportYaw;
                // Si el personaje ya se movió en este tick cuando viajó, el viaje fue después del movimiento.
                command.TeleportFirst = teleportTick != player.TicksSimulated;
                hasPendingTeleport = false;
            }
            uint seq = prediction.Record(command, player.State);
            if (player.State.JustJumped)
            {
                ownJumps++;
                Debug.Log($"[Red] salto-propio jugador={client.Id} n={ownJumps & 0xFF} t={NetBootstrap.Now.ToString("0.0000", CultureInfo.InvariantCulture)}");
            }
            client.SendInputs(seq, prediction.Recent(NetProtocol.InputRedundancy));
            if (controlLog != null) ControlRecording.WriteCommand(controlLog, command);
            if (playback != null)
            {
                foreach (HeistRequest request in playback.TakeRequests(playbackRequests))
                {
                    Request(request);
                    if (request.Kind == HeistRequestKind.CloseContainer && heist != null) heist.NetClosed();
                }
            }
        }

        /// <summary>"-grabar-controles archivo": desde la bienvenida, guarda cada control y cada pedido que se manda.</summary>
        private void StartControlLog(SpawnPoint spawn)
        {
            if (controlLogPath == null || controlLog != null) return;
            string folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(controlLogPath));
            if (!string.IsNullOrEmpty(folder)) System.IO.Directory.CreateDirectory(folder);
            controlLog = new System.IO.StreamWriter(controlLogPath, false, new System.Text.UTF8Encoding(false));
            ControlRecording.WriteHeader(controlLog, spawn.Position, spawn.Yaw);
            Debug.Log($"[Red] grabando los controles en {controlLogPath}");
            NetFeed.Add("Grabando tus controles (para un títere).");
        }

        private void CloseControlLog()
        {
            if (controlLog == null) return;
            controlLog.Flush();
            controlLog.Dispose();
            controlLog = null;
            Debug.Log($"[Red] controles grabados en {controlLogPath}");
        }

        /// <summary>Repite un tick ya jugado al corregir: el movimiento y, si hubo, el viaje.</summary>
        private void Replay(PlayerCommand command)
        {
            if (command.Teleport && command.TeleportFirst) ReplayTeleport(command);
            if (command.HasView) FillCrowd(command.ViewTime);
            else player.Crowd.ClearOthers();
            player.Resimulate(command.Input, tickSeconds);
            if (command.Teleport && !command.TeleportFirst) ReplayTeleport(command);
        }

        private void ReplayTeleport(in PlayerCommand command)
        {
            replaying = true;
            player.Teleport(command.TeleportPosition.ToUnity(), command.TeleportYaw);
            replaying = false;
        }

        /// <summary>
        /// F3 parte A: el propio choca con los otros donde se los ve (en el momento <paramref name="viewTime"/>, en
        /// dieciseisavos de tick). Ese momento viaja con cada control y el servidor choca contra lo mismo.
        /// </summary>
        private void FillCrowd(uint viewTime)
        {
            player.Crowd.ClearOthers();
            if (!collidePlayers) return;
            double time = ServerWorld.ViewSeconds(viewTime, tickSeconds);
            foreach (Remote remote in remotes.Values)
            {
                if (remote.Buffer.Sample(time, out PlayerSnapshot seen)) player.Crowd.AddOther(seen.Position, seen.BodyHeight(player.Tuning), remote.View.Id);
            }
            // F3 parte D: la barrera baja frena al ladrón (igual que en el servidor).
            Litoral.Simulation.Police.PassBarrier barrier = Litoral.Client.Police.PassBarrierView.Instance?.Barrier;
            if (barrier != null && roles != null && roles.Role != null && roles.Role.IsRobber && !roles.Role.IsPolice) barrier.AddTo(player.Crowd);
        }

        private void OnSnapshot(uint tick, List<PlayerSnapshot> players)
        {
            // Una foto que llega antes que la bienvenida (con internet simulada pasa): todavía no se sabe cuál es el propio,
            // y se lo tomaría por otro (chocaría contra sí mismo).
            if (!client.HasWelcome) return;
            double serverTime = tick * (double)tickSeconds;
            serverClock.Observe(serverTime);
            gone.Clear();
            gone.AddRange(remotes.Keys);
            foreach (PlayerSnapshot snapshot in players)
            {
                if (snapshot.Id == client.Id)
                {
                    ServerRobber = snapshot.Robber;
                    SyncRole(snapshot);
                    if (snapshot.Police != ownUniform)
                    {
                        ownUniform = snapshot.Police;
                        foreach (Renderer renderer in modelTemplate.GetComponentsInChildren<Renderer>(true)) Tint(renderer, client.Id, ownUniform);
                    }
                    if (prediction.Reconcile(snapshot, player.State, Replay, () => player.State))
                    {
                        Debug.Log($"[Red] corrección {prediction.Corrections}: {prediction.LastError * 100f:0.#} cm");
                        FillCrowd(crowdView); // al repetir se puso a los otros donde se los veía en cada control
                    }
                    continue;
                }
                gone.Remove(snapshot.Id);
                if (!remotes.TryGetValue(snapshot.Id, out Remote remote)) remote = remotes[snapshot.Id] = Spawn(snapshot.Id);
                remote.Buffer.Add(serverTime, snapshot);
            }
            foreach (byte id in gone)
            {
                Destroy(remotes[id].View.gameObject);
                remotes.Remove(id);
            }
        }

        /// <summary>Si el rol de la ventana no coincide con el del servidor por más de medio segundo (más la demora), toma el del servidor.</summary>
        private void SyncRole(in PlayerSnapshot snapshot)
        {
            if (roles == null || roles.Role == null) return;
            // El turno de policía no se adelanta en la ventana: lo da la mesa de entradas, y se toma ni bien llega.
            if (roles.Role.IsPolice != snapshot.Police)
            {
                roles.SyncFromServer(snapshot.InCity, snapshot.MaskOn, snapshot.Robber, snapshot.Police);
                roleMismatchSince = -1f;
                return;
            }
            bool same = roles.Role.IsRobber == snapshot.Robber && roles.Role.MaskOn == snapshot.MaskOn && roles.Role.InCity == snapshot.InCity;
            if (same || roles.Role.MaskInProgress)
            {
                roleMismatchSince = -1f;
                return;
            }
            if (roleMismatchSince < 0f) roleMismatchSince = Time.unscaledTime;
            if (Time.unscaledTime - roleMismatchSince < 0.5f + client.RoundTripMs / 1000f) return;
            roles.SyncFromServer(snapshot.InCity, snapshot.MaskOn, snapshot.Robber, snapshot.Police);
            roleMismatchSince = -1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8)) showNumbers = !showNumbers;
            if (lobby && client != null && !client.HasWelcome && connectStarted >= 0f && Time.unscaledTime - connectStarted > 6f)
            {
                lobbyError = "No se pudo conectar. ¿Está abierto el servidor?";
                client.Dispose();
                client = null;
                connectStarted = -1f;
            }
            if (client == null) return;
            client.Poll();
            serverClock.Advance(Time.unscaledDeltaTime);
            double renderTime = serverClock.Time - renderDelay;
            crowdView = ServerWorld.ViewTimeOf(renderTime, tickSeconds);
            crowdHasView = crowdView > 0 && remotes.Count > 0;
            FillCrowd(crowdView);
            others.Clear();
            foreach (Remote remote in remotes.Values)
            {
                if (!remote.Buffer.Sample(renderTime, out PlayerSnapshot snapshot)) continue;
                if (remote.View.Show(snapshot))
                {
                    Debug.Log($"[Red] salto-visto jugador={remote.View.Id} n={snapshot.Jumps} " +
                        $"t={NetBootstrap.Now.ToString("0.0000", CultureInfo.InvariantCulture)}");
                }
                remote.Robber = snapshot.Robber;
                remote.Police = snapshot.Police;
                remote.Surrendered = snapshot.Surrendered;
                remote.Detained = snapshot.Detained;
                remote.Arrested = snapshot.Arrested;
                remote.InCity = snapshot.InCity;
                if (remote.Hands != null) remote.Hands.Raised = snapshot.Surrendered || snapshot.Detained || snapshot.Arrested;
                if (remote.UniformShown != snapshot.Police)
                {
                    remote.UniformShown = snapshot.Police;
                    foreach (Renderer renderer in remote.View.GetComponentsInChildren<Renderer>(true)) Tint(renderer, remote.View.Id, snapshot.Police);
                }
                if (remote.Balaclava != null && snapshot.MaskOn != remote.MaskShown)
                {
                    remote.MaskShown = snapshot.MaskOn;
                    remote.Balaclava.SetWorn(snapshot.MaskOn);
                }
                others.Add(new RemoteInfo
                {
                    Id = remote.View.Id, Position = remote.View.transform.position, Robber = remote.Robber, Police = remote.Police,
                    Surrendered = remote.Surrendered, Detained = remote.Detained, Arrested = remote.Arrested, InCity = remote.InCity,
                });
            }
            if (puppet != null) shoulderCamera.Yaw = Mathf.LerpAngle(shoulderCamera.Yaw, puppet.Yaw, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (playback != null)
            {
                shoulderCamera.Yaw = Mathf.LerpAngle(shoulderCamera.Yaw, playback.Yaw, 1f - Mathf.Exp(-20f * Time.deltaTime));
                shoulderCamera.Pitch = playback.Pitch;
            }
            controlLogFlush += Time.unscaledDeltaTime;
            if (controlLog != null && controlLogFlush > 1f)
            {
                controlLog.Flush();
                controlLogFlush = 0f;
            }

            statsTimer += Time.unscaledDeltaTime;
            if (statsTimer >= 1f)
            {
                upRate = (client.BytesSent - lastSent) / statsTimer / 1024f;
                downRate = (client.BytesReceived - lastReceived) / statsTimer / 1024f;
                lastSent = client.BytesSent;
                lastReceived = client.BytesReceived;
                statsTimer = 0f;
                if (++statsCount % 5 == 0) LogStats();
            }
        }

        private int statsFrames;

        private void LogStats()
        {
            int frames = Time.frameCount - statsFrames;
            statsFrames = Time.frameCount;
            Debug.Log($"[Red] cliente {client.Id}: {frames / 5f:0} cuadros/s; ida y vuelta {client.RoundTripMs} ms; sube {upRate:0.0} kB/s, baja {downRate:0.0} kB/s; " +
                $"correcciones {prediction.Corrections} (error máx. {prediction.MaxError * 100f:0.#} cm); sin confirmar {prediction.Pending}; " +
                $"perdidos simulados {client.SimulatedDrops}; frenadas contra otros {player.Crowd.Blocks}");
        }

        private Remote Spawn(byte id)
        {
            var root = new GameObject($"Jugador {id} (remoto)");
            root.SetActive(false);
            GameObject model = Instantiate(modelTemplate, root.transform, false);
            model.name = "Modelo";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            // Las piezas quedan prendidas o apagadas como en el modelo propio; solo se deshace lo que la cámara oculta de cerca.
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Tint(renderer, id);
            }
            model.TryGetComponent(out BalaclavaView balaclava);
            balaclava?.SetWorn(false);
            // F3 parte C: las manos arriba (rendido o esposado) también se ven en los demás.
            if (!model.TryGetComponent(out HandsUpPose hands)) hands = model.AddComponent<HandsUpPose>();
            var view = root.AddComponent<RemoteCharacter>();
            view.Id = id;
            view.Tuning = player.Tuning;
            var driver = root.AddComponent<CharacterAnimatorDriver>();
            driver.Bind(view, model.GetComponentInChildren<Animator>(true));
            root.SetActive(true);
            return new Remote { View = view, Balaclava = balaclava, Hands = hands };
        }

        /// <summary>
        /// Cada jugador con la ropa de un color (el 1, la de siempre), para distinguirlos; de turno, el uniforme azul de la
        /// policía (F3 parte B), igual para todos.
        /// </summary>
        private void Tint(Renderer renderer, byte id, bool police = false)
        {
            if (!renderer.name.StartsWith("Ropa") || !originalColors.TryGetValue(renderer.name, out Color original)) return;
            if (police) renderer.material.color = Uniform;
            else renderer.material.color = id <= 1 ? original : Shirts[(id - 1) % Shirts.Length] * new Color(0.75f, 0.75f, 0.75f, 1f);
        }

        /// <summary>F3 parte B: el uniforme (multiplica la ropa: queda azul oscuro) y el nombre de un policía.</summary>
        private static readonly Color Uniform = new Color(0.42f, 0.62f, 1.5f, 1f);
        private static readonly Color PoliceName = new Color(0.55f, 0.75f, 1f, 1f);
        private bool ownUniform;

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (lobby)
            {
                DrawLobby();
                return;
            }
            if (client == null) return;
            DrawNames();
            if (!client.HasWelcome)
            {
                HudKit.Begin();
                HudKit.Shadowed(new Rect(0, HudKit.H * 0.42f, HudKit.W, 30f), "Conectando…", HudKit.Text(22, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
            }
            if (showNumbers) DrawNumbers();
        }

        private void DrawNames()
        {
            Camera view = Camera.main;
            if (view == null) return;
            nameStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Max(12, Screen.height / 40),
                font = HudKit.Archivo,
            };
            foreach (Remote remote in remotes.Values)
            {
                Vector3 position = remote.View.transform.position + Vector3.up * 2.15f;
                Vector3 screen = view.WorldToScreenPoint(position);
                if (screen.z <= 0f || screen.z > 60f) continue;
                var rect = new Rect(screen.x - 100f, Screen.height - screen.y - 14f, 200f, 28f);
                string name = client.NameOf(remote.View.Id);
                nameStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), name, nameStyle);
                // F3 parte E: los del grupo, en verde (y con un rombo).
                bool mate = client.Crew != null && client.Crew.InGroup(remote.View.Id);
                nameStyle.normal.textColor = mate ? (Color)HudKit.Green : remote.Robber ? (Color)HudKit.Red : remote.Police ? PoliceName : Color.white;
                GUI.Label(rect, remote.Police ? "★ " + name : mate ? "◆ " + name : name, nameStyle);
            }
        }

        private void DrawNumbers()
        {
            if (numbersStyle == null)
            {
                numbersStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.Max(12, Screen.height / 34) };
                numbersStyle.normal.textColor = Color.white;
            }
            string who = client.HasWelcome ? $"{client.NameOf(client.Id)} (jugador {client.Id})" : "Conectando…";
            if (puppet != null) who += $" · títere: {puppet.Name}";
            if (playback != null) who += $" · repite: {playback.Name}";
            if (controlLog != null) who += " · grabando controles";
            string lag = lagMs > 0 || lossPercent > 0f ? $"\nInternet simulada: {lagMs} ms, {lossPercent:0.#} % perdido" : "";
            string text = $"{who}\nIda y vuelta: {client.RoundTripMs} ms · sube {upRate:0.0} kB/s · baja {downRate:0.0} kB/s" +
                $"\nCorrecciones: {prediction.Corrections} · otros: {remotes.Count}{lag}";
            // Arriba al centro, debajo de la brújula (a la izquierda está el minimapa).
            float width = numbersStyle.fontSize * 24f;
            float height = numbersStyle.fontSize * (lag.Length > 0 ? 5.4f : 4.2f);
            GUI.Box(new Rect((Screen.width - width) * 0.5f, Screen.height * 0.075f, width, height), text, numbersStyle);
        }

        private void DrawLobby()
        {
            GUI.depth = -20;
            HudKit.Begin();
            HudKit.Fill(new Rect(0, 0, HudKit.W, HudKit.H), new Color(0.04f, 0.04f, 0.06f, 0.72f));
            var rect = new Rect((HudKit.W - 460f) * 0.5f, HudKit.H * 0.5f - 200f, 460f, 380f);
            HudKit.Panel(rect, HudKit.InkSolid, 12);
            HudKit.Label(new Rect(rect.x, rect.y + 26f, rect.width, 30f), "LITORAL", HudKit.Text(28, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, rect.y + 60f, rect.width, 18f), "ENTRAR A LA PARTIDA", HudKit.Text(12, true, true, TextAnchor.MiddleCenter), HudKit.Orange);

            float x = rect.x + 40f;
            float width = rect.width - 80f;
            float y = rect.y + 104f;
            nameField = Field(new Rect(x, y, width, 64f), "Tu nombre", "nombre", nameField, PlayerNames.MaxLength);
            serverField = Field(new Rect(x, y + 80f, width, 64f), "Servidor", "servidor", serverField, 40);
            bool connecting = client != null && !client.HasWelcome;
            string status = connecting ? "Conectando…" : lobbyError;
            if (!string.IsNullOrEmpty(status))
            {
                HudKit.Label(new Rect(x, y + 156f, width, 20f), status, HudKit.Text(14, false, true, TextAnchor.MiddleCenter),
                    connecting ? HudKit.CreamDim : HudKit.Red);
            }
            var button = new Rect(x, rect.yMax - 72f, width, 46f);
            bool ready = PlayerNames.Clean(nameField) != "Jugador" || (nameField ?? "").Trim().Length >= 2;
            bool hot = button.Contains(Event.current.mousePosition);
            HudKit.Panel(button, ready && !connecting ? (hot ? new Color32(255, 186, 110, 255) : HudKit.Orange) : new Color32(255, 255, 255, 30), 8);
            HudKit.Label(button, "Entrar", HudKit.Text(18, true, false, TextAnchor.MiddleCenter), ready && !connecting ? HudKit.Dark : HudKit.CreamDim);
            Event e = Event.current;
            bool submit = (e.type == EventType.MouseDown && hot) || (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter));
            if (submit && ready && !connecting)
            {
                e.Use();
                Connect();
            }
            HudKit.Shadowed(new Rect(0, HudKit.H - 46f, HudKit.W, 20f), "Nombre de 2 a 16 letras · Enter para entrar",
                HudKit.Text(13, false, true, TextAnchor.MiddleCenter), HudKit.CreamDim);
        }

        private static string Field(Rect rect, string label, string controlName, string value, int max)
        {
            HudKit.Label(new Rect(rect.x, rect.y, rect.width, 18f), label.ToUpperInvariant(), HudKit.Text(12, true, true), HudKit.CreamDim);
            var box = new Rect(rect.x, rect.y + 22f, rect.width, 40f);
            HudKit.Panel(box, new Color32(255, 255, 255, 22), 6);
            GUIStyle style = HudKit.Text(18, false, false, TextAnchor.MiddleLeft);
            style.normal.textColor = HudKit.Cream;
            style.focused.textColor = HudKit.Cream;
            style.padding = new RectOffset(12, 12, 0, 0);
            GUI.SetNextControlName(controlName);
            string result = GUI.TextField(box, value ?? "", max, style);
            if (string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()) && controlName == "nombre") GUI.FocusControl("nombre");
            return result;
        }
    }
}
