using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Fame;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Client.Roles;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Fame;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Robbery;
using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Interface
{
    /// <summary>
    /// La pantalla de juego (GDD §17), limpia según docs/direccion-de-arte.md §9 (MB.4): cada dato en un solo lugar.
    /// Arriba: minimapa y zona (izquierda); rumbo, la franja de estado que dura y un solo cartel a la vez con cola (centro);
    /// el objetivo (derecha). A media altura a la derecha, lo que vas juntando ("+ $ 878", "+ Notebook").
    /// Abajo: vida (izquierda); rol, modo, fama y bonos, y la única barra de acción (centro); la plata, la cuenta y las ranuras (derecha).
    /// El menú junto al objeto lo dibujan <see cref="HeistHud"/>, <see cref="FenceHud"/> y compañía; el parte, <see cref="CustodyHud"/>.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        // Carteles (§9.3): uno a la vez, de 2,5 a 5 s, con cola por prioridad.
        private const float BannerMinSeconds = 2.5f;
        private const float BannerSeconds = 4.5f;
        private const float BannerArrestSeconds = 5f;
        private const float QueueStaleSeconds = 8f;
        private const float StatusPulseSeconds = 2.5f;
        private const float FeedSeconds = 4f;
        private const int FeedLines = 3;
        private const float MapSize = 200f;
        private const float MapMeters = 170f;
        private const float Margin = 28f;
        private const float CompassWidth = 560f;
        private const float CompassTop = 24f;
        private const float CompassHeight = 34f;

        /// <summary>Prioridad de un cartel: arresto > persecución > alarma > logro > información.</summary>
        private enum Priority { Info = 1, Achievement = 2, Alarm = 3, Chase = 4, Arrest = 5 }

        /// <summary>Lo que dura y tiene un solo lugar: la franja debajo del rumbo.</summary>
        private enum Status { None, Surrender, Denounced, OnScene, Alarm, Sweep }

        /// <summary>F3 parte E: el fondo de la franja del rastrillaje (naranja oscuro; en el último minuto, rojo).</summary>
        private static readonly Color SweepBack = new Color32(150, 84, 20, 235);

        /// <summary>F3 parte E: la fama, el grupo y la visita que dice el servidor (null sin red).</summary>
        private static Litoral.Net.CrewView Crew =>
            Litoral.Client.Red.NetClientHost.Instance != null && Litoral.Client.Red.NetClientHost.Instance.Joined ? Litoral.Client.Red.NetClientHost.Instance.Crew : null;

        /// <summary>
        /// Avisos que anuncian un estado que ya muestra la franja: no salen como cartel (la franja aparece grande al empezar).
        /// Y el "¿Abrir la cuenta?" del banco, que ya pregunta el menú de la ventanilla.
        /// </summary>
        private static readonly HashSet<string> ShownByStatus = new HashSet<string>
        {
            "¡TE VIO LA POLICÍA!", "TE PERDIERON DE VISTA", "¡MANOS ARRIBA!", "GOLPE DENUNCIADO", "¡LLEGÓ LA POLICÍA!",
            "CERCO EN EL PASO", "¡SALTÓ LA ALARMA!", "¿ABRIR LA CUENTA?",
        };

        [SerializeField] private NeighborhoodHud screen;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private FenceController fence;
        [SerializeField] private FameController fame;
        [SerializeField] private CustodyController custody;
        [SerializeField] private Litoral.Client.Banking.BankController bank;
        [SerializeField] private Litoral.Client.Trash.TrashController trash;
        [SerializeField] private Litoral.Client.Parador.ParadorController parador;
        [SerializeField] private Litoral.Client.Missions.MissionController mission;
        [Tooltip("Centro de cada calle (los mismos datos que usa la policía)")]
        [SerializeField] private Litoral.Client.Map.StreetSettings streets;
        [Header("Mapa: la costa (ver tools/blender/barrio_modelo.py)")]
        [SerializeField] private float avenueWest = 360f;
        [SerializeField] private float parkWest = 384f;
        [SerializeField] private float cliffWest = 424f;
        [SerializeField] private float walkWest = 444f;
        [SerializeField] private float riverWest = 458f;
        [SerializeField] private Vector2 bridgeZ = new Vector2(392f, 410f);
        [SerializeField] private Vector2 walkwayZ = new Vector2(180f, 195f);
        [SerializeField] private float cityNorth = 375f;

        private sealed class Banner
        {
            public string Title;
            public string Text;
            public Color Accent;
            public Priority Priority;
            public float Arrived;
            public float Shown = -1f;
        }

        private readonly struct FeedLine
        {
            public readonly string Text;
            public readonly Color Color;
            public readonly float Time;

            public FeedLine(string text, Color color, float time)
            {
                Text = text;
                Color = color;
                Time = time;
            }
        }

        private readonly List<Banner> queue = new List<Banner>();
        private readonly List<FeedLine> feed = new List<FeedLine>();
        private readonly Dictionary<string, int> bagCounts = new Dictionary<string, int>();
        private Banner banner;
        private float lastSeen = -100f;
        private readonly HashSet<string> seenAtLast = new HashSet<string>();
        private Status status;
        private float statusSince;
        private int lastCash;
        private Backpack watchedBag;
        private Texture2D arrow;
        private Camera view;
        private bool showFps;

        /// <summary>Dónde quedó la fila de rol y fama (el códex pone su "K" al lado).</summary>
        public static Rect StatusRow { get; private set; }

        private void Start()
        {
            showFps = CommandLine.Has("-fps");
        }

        private void Update()
        {
            CollectMessages();
            UpdateBanner();
            UpdateStatus();
            WatchBag();
            MeasureArea();
        }

        // ------------------------------------------------------------------ medición del área (§9.2: 12 % en reposo, 18 % en acción)

        private float nextSample;
        private float nextMask;
        private readonly List<float>[] areas = { new List<float>(), new List<float>() };

        /// <summary>Cada 0,25 s anota cuánto tapa la pantalla de juego (sin ventanas abiertas ni el parte), en reposo o en acción.</summary>
        private void MeasureArea()
        {
            if (Time.time < nextSample || Time.time < 3f) return;
            nextSample = Time.time + 0.25f;
            if (ModalUi.Open || (screen != null && screen.Hidden) || (custody != null && custody.State != null && custody.State.InReport)) return;
            int k = InAction() ? 1 : 0;
            areas[k].Add(HudKit.LastArea);
            // Para revisar a ojo: "-mascaras-area <carpeta>" guarda lo que tapa el HUD cada 4 s.
            string folder = CommandLine.Get("-mascaras-area");
            if (folder != null && Time.time >= nextMask)
            {
                nextMask = Time.time + 4f;
                System.IO.Directory.CreateDirectory(folder);
                HudKit.MaskRequest = System.IO.Path.Combine(folder, $"mascara-{Time.time:000.0}-{HudKit.LastArea * 100f:00}.png");
            }
        }

        /// <summary>
        /// En acción: golpe en curso, policía avisada o persiguiendo, rendido, con una acción larga, o con algo en pantalla
        /// que no está en calma (un cartel, la franja o un menú junto a un objeto). En calma, solo lo fijo.
        /// </summary>
        private bool InAction()
        {
            if (banner != null || status != Status.None || Time.frameCount - ObjectMenu.LastFrame <= 2) return true;
            HeistState state = heist != null ? heist.State : null;
            if (state != null && state.Outcome == HeistOutcome.InProgress && (state.Started || state.Police != PoliceState.None || state.Alarm != AlarmState.Armed)) return true;
            if (custody != null && custody.State != null && custody.State.Status != CustodyStatus.Free) return true;
            return heist != null && heist.State != null && heist.State.Active != null;
        }

        private void OnApplicationQuit()
        {
            string Line(int k)
            {
                List<float> list = areas[k];
                if (list.Count == 0) return "sin datos";
                list.Sort();
                float sum = 0f;
                foreach (float a in list) sum += a;
                float p95 = list[Mathf.Min(list.Count - 1, Mathf.FloorToInt(list.Count * 0.95f))];
                return $"pico (95 %) {p95 * 100f:0.0} %, promedio {sum / list.Count * 100f:0.0} % ({list.Count} muestras)";
            }
            Debug.Log($"[HUD] Área en calma: {Line(0)}. En acción: {Line(1)}.");
        }

        // ------------------------------------------------------------------ carteles con cola

        /// <summary>Junta el aviso más nuevo de cada sistema y lo manda al cartel, a la franja o a la lista de botín.</summary>
        private void CollectMessages()
        {
            // Avisos de la partida en red (entró, salió, cayó): a la lista de abajo.
            while (Litoral.Client.Red.NetFeed.TryTake(out string notice)) AddFeed(notice, HudKit.Sky);
            Consider(roles.MessageTitle, roles.MessageText, true, roles.MessageTime, Priority.Info, HudKit.Cream);
            if (heist != null) Consider(heist.MessageTitle, heist.MessageText, heist.MessageGood, heist.MessageTime, heist.MessageGood ? Priority.Achievement : Priority.Alarm, HudKit.Orange);
            if (fence != null) Consider(fence.MessageTitle, fence.MessageText, fence.MessageGood, fence.MessageTime, fence.MessageGood ? Priority.Info : Priority.Alarm, HudKit.Orange);
            if (fame != null) Consider(fame.MessageTitle, fame.MessageText, true, fame.MessageTime, Priority.Achievement, HudKit.Orange);
            if (bank != null) Consider(bank.MessageTitle, bank.MessageText, bank.MessageGood || bank.MessageAsk, bank.MessageTime, Priority.Info, HudKit.Cream);
            var map = Litoral.Client.Map.BigMap.Instance;
            if (map != null) Consider(map.MessageTitle, map.MessageText, true, map.MessageTime, Priority.Info, HudKit.Sky);
            if (trash != null) Consider(trash.MessageTitle, trash.MessageText, true, trash.MessageTime, Priority.Info, HudKit.Cream);
            if (parador != null) Consider(parador.MessageTitle, parador.MessageText, parador.MessageGood, parador.MessageTime, Priority.Info, HudKit.Green);
            if (mission != null) Consider(mission.MessageTitle, mission.MessageText, true, mission.MessageTime, Priority.Achievement, HudKit.Orange);
            var desk = Litoral.Client.Police.PoliceDesk.Instance;
            if (desk != null) Consider(desk.MessageTitle, desk.MessageText, desk.MessageGood, desk.MessageTime, Priority.Info, HudKit.Sky);
            if (custody != null) Consider(custody.MessageTitle, custody.MessageText, custody.MessageGood, custody.MessageTime, custody.MessageGood ? Priority.Info : Priority.Arrest, HudKit.Red);
            var arrest = Litoral.Client.Police.ArrestController.Instance;
            if (arrest != null) Consider(arrest.MessageTitle, arrest.MessageText, arrest.MessageGood, arrest.MessageTime, arrest.MessageGood ? Priority.Achievement : Priority.Arrest, arrest.MessageGood ? HudKit.Sky : HudKit.Red);
            var crewMessages = Litoral.Client.Red.CrewController.Instance;
            if (crewMessages != null) Consider(crewMessages.MessageTitle, crewMessages.MessageText, crewMessages.MessageGood, crewMessages.MessageTime,
                crewMessages.MessageGood ? Priority.Info : Priority.Alarm, crewMessages.MessageGood ? HudKit.Green : HudKit.Orange);
            var barrier = Litoral.Client.Police.PassBarrierView.Instance;
            if (barrier != null) Consider(barrier.MessageTitle, barrier.MessageText, barrier.MessageGood, barrier.MessageTime, barrier.MessageGood ? Priority.Info : Priority.Alarm, barrier.MessageGood ? HudKit.Sky : HudKit.Red);
        }

        private void Consider(string title, string text, bool good, float time, Priority priority, Color accent)
        {
            // Dos avisos del mismo instante (llegar al Parador y completar la misión) entran los dos; cada uno, una sola vez.
            if (string.IsNullOrEmpty(title) || time < lastSeen) return;
            if (time > lastSeen)
            {
                lastSeen = time;
                seenAtLast.Clear();
            }
            if (!seenAtLast.Add(title)) return;
            // La plata que entra va a la lista de botín, no a un cartel (la de la mochila la anota WatchBag).
            if (title.StartsWith("+ "))
            {
                AddFeed(title.Replace(" EN EFECTIVO", "").Replace(" DEL CAJERO", ""), HudKit.Orange);
                return;
            }
            if (ShownByStatus.Contains(title)) return;
            // Con una ventana abierta (mochila, mueble) solo pasa lo urgente; lo demás ya lo dice la ventana.
            if (ModalUi.Open && priority < Priority.Alarm) return;
            Color color = good ? (accent == HudKit.Red ? HudKit.Cream : accent) : HudKit.Red;
            queue.Add(new Banner { Title = title, Text = text, Accent = color, Priority = priority, Arrived = Time.time });
        }

        /// <summary>Un cartel a la vez: el que está se queda 2,5 s si hay cola (hasta 4,5 s si no), uno más urgente lo corta.</summary>
        private void UpdateBanner()
        {
            float now = Time.time;
            queue.RemoveAll(b => now - b.Arrived > QueueStaleSeconds && b.Priority < Priority.Chase);
            Banner best = null;
            foreach (Banner b in queue)
                if (best == null || b.Priority > best.Priority) best = b; // a igual prioridad, el más viejo
            if (banner != null)
            {
                float shown = now - banner.Shown;
                float limit = banner.Priority == Priority.Arrest ? BannerArrestSeconds : BannerSeconds;
                bool urgent = best != null && best.Priority > banner.Priority && shown > 0.6f;
                bool next = best != null && shown >= BannerMinSeconds;
                if (shown >= limit || urgent || next) banner = null;
            }
            if (banner == null && best != null)
            {
                queue.Remove(best);
                best.Shown = now;
                banner = best;
            }
        }

        /// <summary>Cartel grande, debajo de la franja (o del rumbo). Con una ventana abierta, abajo.</summary>
        private void DrawBanner(float top)
        {
            if (banner == null) return;
            float since = Time.time - banner.Shown;
            float limit = banner.Priority == Priority.Arrest ? BannerArrestSeconds : BannerSeconds;
            float alpha = Mathf.Clamp01(since / 0.15f) * Mathf.Clamp01((limit - since) / 0.5f);
            GUIStyle titleStyle = HudKit.Text(40, true, false, TextAnchor.UpperCenter);
            GUIStyle textStyle = HudKit.Text(18, false, false, TextAnchor.UpperCenter, true);
            // El ancho lo manda el título; el texto se acomoda en hasta dos o tres líneas.
            float width = Mathf.Clamp(Mathf.Max(HudKit.Width(banner.Title.ToUpperInvariant(), titleStyle) + 64f,
                Mathf.Min(HudKit.Width(banner.Text ?? "", textStyle) + 48f, 520f)), 400f, 680f);
            float textHeight = string.IsNullOrEmpty(banner.Text) ? 0f : HudKit.Height(banner.Text, textStyle, width - 48f);
            float height = 18f + 46f + (textHeight > 0f ? textHeight + 4f : 0f) + 16f;
            var rect = new Rect((HudKit.W - width) / 2f, top, width, height);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudKit.Frame(rect, banner.Accent, 10);
            HudKit.Label(new Rect(rect.x + 24f, rect.y + 16f, width - 48f, 46f), banner.Title.ToUpperInvariant(), titleStyle, HudKit.Cream);
            if (textHeight > 0f)
                HudKit.Label(new Rect(rect.x + 24f, rect.y + 64f, width - 48f, textHeight), banner.Text, textStyle, HudKit.Cream);
            GUI.color = previous;
        }

        // ------------------------------------------------------------------ franja de estado (lo que dura)

        private Status CurrentStatus(out string text, out Color back, out float progress)
        {
            text = null;
            back = HudKit.Card;
            progress = -1f;
            HeistState state = heist != null ? heist.State : null;
            // F3 parte C: esposado, lo que le hacen o lo que hace con otro, y la orden de rendirse (en red).
            var arrest = Litoral.Client.Police.ArrestController.Instance;
            if (arrest != null && arrest.StatusLine(out string arrestText, out float arrestProgress))
            {
                text = arrestText;
                progress = arrestProgress;
                return Status.Surrender;
            }
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered)
            {
                text = "MANOS ARRIBA";
                return Status.Surrender;
            }
            // Sin policía IA (F2): la denuncia deja una marca en el mapa de la policía; vienen los policías que estén de turno.
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Police == PoliceState.Dispatched)
            {
                text = "DENUNCIADO · MARCA EN EL MAPA DE LA POLICÍA";
                return Status.Denounced;
            }
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Police == PoliceState.OnScene)
            {
                text = "LA POLICÍA ESTÁ EN EL LOCAL";
                return Status.OnScene;
            }
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Alarm == AlarmState.Countdown)
            {
                text = $"LA ALARMA SUENA EN {Clock(state.AlarmCountdown)}";
                return Status.Alarm;
            }
            // F3 parte E: el rastrillaje se acerca (en los últimos minutos de la visita).
            Litoral.Net.CrewView crew = Crew;
            if (crew != null && crew.InCity && crew.VisitLeft <= crew.VisitWarnSeconds)
            {
                bool last = crew.VisitLeft <= crew.LastSeconds;
                text = last ? $"RASTRILLAJE EN {Clock(crew.VisitLeft)} · SALÍ YA" : $"RASTRILLAJE EN {Clock(crew.VisitLeft)} · SALÍ DE LA CIUDAD";
                back = last ? HudKit.AlarmRed : SweepBack;
                return Status.Sweep;
            }
            return Status.None;
        }

        private void UpdateStatus()
        {
            Status now = CurrentStatus(out _, out _, out _);
            if (now == status) return;
            status = now;
            statusSince = Time.time;
        }

        /// <summary>La franja: un solo lugar para lo que dura. Al empezar un estado se ve más grande. Devuelve dónde sigue lo de abajo.</summary>
        private float DrawStatus(float top)
        {
            if (CurrentStatus(out string text, out Color back, out float progress) == Status.None) return DrawVisit(top);
            float pulse = Mathf.Clamp01(1f - (Time.time - statusSince) / StatusPulseSeconds);
            GUIStyle style = HudKit.Text(pulse > 0f ? 30 : 24, true, false, TextAnchor.MiddleCenter);
            float width = Mathf.Max(420f, HudKit.Width(text, style) + 64f);
            float line = pulse > 0f ? 52f : 44f;
            float height = line + (progress >= 0f ? 12f : 0f);
            var rect = new Rect((HudKit.W - width) / 2f, top, width, height);
            HudKit.Frame(rect, back == HudKit.AlarmRed ? Color.clear : HudKit.Red, 8, back);
            HudKit.Label(new Rect(rect.x, rect.y + 2f, width, line), text, style, HudKit.Cream);
            if (progress >= 0f)
                HudKit.Bar(new Rect(rect.x + 24f, rect.y + line - 2f, width - 48f, 6f), progress, HudKit.Red, new Color(1f, 1f, 1f, 0.2f));
            return rect.yMax + 10f;
        }

        /// <summary>F3 parte E: en calma, lo que le queda a la visita, chico debajo de la brújula ("RASTRILLAJE EN 38 MIN").</summary>
        private float DrawVisit(float top)
        {
            Litoral.Net.CrewView crew = Crew;
            if (crew == null || !crew.InCity || crew.VisitSeconds <= 0) return top;
            string text = $"RASTRILLAJE EN {Mathf.CeilToInt(crew.VisitLeft / 60f)} MIN";
            GUIStyle style = HudKit.Text(15, true, true, TextAnchor.MiddleCenter);
            float width = HudKit.Width(text, style) + 28f;
            var rect = new Rect((HudKit.W - width) / 2f, top, width, 26f);
            HudKit.Panel(rect, HudKit.Card, 6);
            HudKit.Label(rect, text, style, HudKit.CreamDim);
            return rect.yMax + 10f;
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (screen != null && screen.Hidden) return;
            if (custody != null && custody.State != null && custody.State.InReport) return; // el parte ocupa la pantalla
            HudKit.Begin();
            if (view == null) view = Camera.main;

            if (ModalUi.Open)
            {
                // Con una ventana abierta (mochila, mueble, reducidor) solo lo urgente, abajo.
                DrawBanner(HudKit.H - 150f);
                return;
            }

            DrawMap();
            DrawCompass();
            float y = DrawStatus(CompassTop + CompassHeight + 10f);
            DrawBanner(y);
            DrawObjective();
            DrawFeed();
            DrawHealth();
            DrawRoleAndFame();
            DrawSlots();
            DrawLongAction();
            if (showFps)
                HudKit.Label(new Rect(HudKit.W - 70f, 6f, 60f, 16f), $"{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):0} FPS",
                    HudKit.Text(16, false, true, TextAnchor.UpperRight), HudKit.CreamDim);
        }

        // ------------------------------------------------------------------ minimapa

        private void DrawMap()
        {
            var frame = new Rect(Margin, Margin, MapSize, MapSize);
            HudKit.Panel(new Rect(frame.x - 3f, frame.y - 3f, frame.width + 6f, frame.height + 6f), new Color32(20, 18, 24, 220), 12);
            GUI.BeginGroup(frame);
            Vector3 me = player.transform.position;
            float k = MapSize / MapMeters;

            if (InParador)
            {
                DrawParadorMap(me, k);
                GUI.EndGroup();
                HudKit.Shadowed(new Rect(frame.x, frame.yMax + 8f, 300f, 20f), "EL PARADOR · ZONA SEGURA", HudKit.Text(16, true, true), HudKit.Green);
                return;
            }
            HudKit.Fill(new Rect(0, 0, MapSize, MapSize), new Color32(233, 226, 211, 255));
            // Calles (las de la grilla), la peatonal y la avenida
            Color street = Color.white;
            float half = 7.5f;
            float[] xs = streets.StreetXs;
            float[] zs = streets.StreetZs;
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i] > avenueWest) continue;
                World(me, k, xs[i] - half, xs[i] + half, -60f, cityNorth + 60f, street);
            }
            foreach (float z in zs)
            {
                bool walkway = z > walkwayZ.x && z < walkwayZ.y;
                World(me, k, -60f, avenueWest, z - half, z + half, walkway ? new Color32(238, 214, 170, 255) : street);
            }
            World(me, k, avenueWest, parkWest, -400f, 800f, street);
            // La costa: parque, barranca, paseo y río; el Puente
            World(me, k, parkWest, cliffWest, -400f, 800f, new Color32(169, 201, 138, 255));
            World(me, k, cliffWest, walkWest, -400f, 800f, new Color32(127, 165, 106, 255));
            World(me, k, walkWest, riverWest, -400f, 800f, new Color32(216, 201, 168, 255));
            World(me, k, riverWest, 3000f, -400f, 800f, new Color32(111, 163, 199, 255));
            World(me, k, parkWest, 3000f, bridgeZ.x, bridgeZ.y, new Color32(201, 198, 192, 255));

            // La ruta del GPS (violeta), debajo de las marcas
            Litoral.Client.Map.BigMap.DrawGpsLine(new Rect(0f, 0f, MapSize, MapSize), w => MapPoint(me, k, w.x, w.z), 4f);

            // Marcas: el kiosco, el reducidor, el banco y vos
            if (heist != null && heist.State != null)
            {
                Vector3 shop = ToUnity(heist.Layout.FrontDoorOutside);
                Marker(me, k, shop, 22f, HudKit.Red, "K", 6);
            }
            if (fence != null && fence.isActiveAndEnabled && fence.State != null) Marker(me, k, fence.VanPosition, 22f, HudKit.Blue, "$", 11);
            if (bank != null && bank.State != null) Marker(me, k, bank.EntrancePosition, 22f, HudKit.Green, "B", 6);
            // F3 parte E: los del grupo (verdes, con la inicial).
            Litoral.Net.CrewView crew = Crew;
            var host = Litoral.Client.Red.NetClientHost.Instance;
            if (crew != null && crew.Members.Count > 1)
            {
                foreach (Litoral.Client.Red.NetClientHost.RemoteInfo other in host.Others)
                {
                    if (!crew.InGroup(other.Id)) continue;
                    string name = host.NameOf(other.Id);
                    Marker(me, k, other.Position, 16f, HudKit.Green, name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : null, 8, true);
                }
            }
            DrawArrow(new Vector2(MapSize / 2f, MapSize / 2f), player.State.FacingYaw, 26f);
            GUI.EndGroup();

            HudKit.Shadowed(new Rect(frame.x, frame.yMax + 8f, 300f, 20f), monitor.InCity ? "LA CIUDAD" : "EL CORDÓN",
                HudKit.Text(16, true, true), HudKit.Cream);
        }

        private bool InParador => parador != null && parador.InParador;

        /// <summary>El minimapa en el Parador: el campo, la ruta, el predio y los edificios; Cacho, la computadora (M), la ruleta (R) y la salida.</summary>
        private void DrawParadorMap(Vector3 me, float k)
        {
            HudKit.Fill(new Rect(0, 0, MapSize, MapSize), Litoral.Client.Parador.ParadorPlan.Grass);
            Vector3 o = parador.OriginPosition;
            foreach (var area in Litoral.Client.Parador.ParadorPlan.Areas)
                World(me, k, o.x + area.Box.xMin, o.x + area.Box.xMax, o.z + area.Box.yMin, o.z + area.Box.yMax, area.Color);
            Marker(me, k, parador.CachoPosition, 22f, HudKit.Green, "C", 11);
            if (parador.ComputerPosition is Vector3 computer) Marker(me, k, computer, 22f, HudKit.Sky, "M", 11);
            if (parador.RoulettePosition is Vector3 table) Marker(me, k, table, 22f, HudKit.Red, "R", 11);
            Marker(me, k, parador.ExitCenter, 22f, HudKit.Orange, "→", 6);
            DrawArrow(new Vector2(MapSize / 2f, MapSize / 2f), player.State.FacingYaw, 26f);
        }

        private static Vector3 ToUnity(Litoral.Simulation.Mathematics.Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        private static Vector2 MapPoint(Vector3 me, float k, float x, float z) =>
            new Vector2(MapSize / 2f + (x - me.x) * k, MapSize / 2f - (z - me.z) * k);

        private static void World(Vector3 me, float k, float x0, float x1, float z0, float z1, Color color)
        {
            Vector2 a = MapPoint(me, k, x0, z1);
            Vector2 b = MapPoint(me, k, x1, z0);
            var rect = Rect.MinMaxRect(Mathf.Max(a.x, -2f), Mathf.Max(a.y, -2f), Mathf.Min(b.x, MapSize + 2f), Mathf.Min(b.y, MapSize + 2f));
            if (rect.width <= 0f || rect.height <= 0f) return;
            HudKit.Fill(rect, color);
        }

        private static void Marker(Vector3 me, float k, Vector3 where, float size, Color color, string letter, int radius,
            bool border = false, bool clampToEdge = true)
        {
            Vector2 p = MapPoint(me, k, where.x, where.z);
            float inset = size / 2f + 2f;
            bool outside = p.x < inset || p.y < inset || p.x > MapSize - inset || p.y > MapSize - inset;
            if (outside && !clampToEdge) return;
            p.x = Mathf.Clamp(p.x, inset, MapSize - inset);
            p.y = Mathf.Clamp(p.y, inset, MapSize - inset);
            var rect = new Rect(p.x - size / 2f, p.y - size / 2f, size, size);
            if (border) HudKit.Panel(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), Color.white, radius + 2);
            HudKit.Panel(rect, color, radius);
            if (letter != null)
                HudKit.Label(rect, letter, HudKit.Text(13, true, true, TextAnchor.MiddleCenter), Color.white);
        }

        private void DrawArrow(Vector2 center, float yaw, float size)
        {
            if (arrow == null) arrow = MakeArrow();
            Matrix4x4 previous = GUI.matrix;
            // Dentro del grupo del mapa el dibujo se corre (Margin, Margin) antes de escalar: el pivote va en esas coordenadas.
            Vector3 pivot = new Vector3(center.x + Margin, center.y + Margin, 0f);
            GUI.matrix = previous * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, yaw)) * Matrix4x4.Translate(-pivot);
            GUI.DrawTexture(new Rect(center.x - size * 0.42f, center.y - size / 2f, size * 0.84f, size), arrow);
            GUI.matrix = previous;
        }

        /// <summary>Flecha del jugador (punta arriba), oscura con borde blanco.</summary>
        private static Texture2D MakeArrow()
        {
            const int w = 44, h = 52;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            Vector2[] shape = { new Vector2(22, 49), new Vector2(40, 4), new Vector2(22, 15), new Vector2(4, 4) };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float distance = EdgeDistance(p, shape);
                    bool inside = Inside(p, shape);
                    Color color = Color.clear;
                    if (inside) color = distance > 4f ? (Color)HudKit.Dark : Color.white;
                    else if (distance < 1f) color = new Color(1f, 1f, 1f, 1f - distance);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            return texture;
        }

        private static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static float EdgeDistance(Vector2 p, Vector2[] poly)
        {
            float best = float.PositiveInfinity;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        // ------------------------------------------------------------------ rumbo

        /// <summary>Una marca en el rumbo con fondo propio, para que no se pise con la letra que tiene abajo.</summary>
        private static void CompassMark(Rect bar, float x, string label, float width, GUIStyle style, Color color)
        {
            x = Mathf.Clamp(x, bar.x + width / 2f + 4f, bar.xMax - width / 2f - 4f);
            var pill = new Rect(x - width / 2f, bar.y + 4f, width, bar.height - 8f);
            HudKit.Panel(pill, new Color32(20, 18, 24, 235), 14);
            HudKit.Label(pill, label, style, color);
        }

        private void DrawCompass()
        {
            if (view == null) return;
            const float width = CompassWidth;
            var rect = new Rect((HudKit.W - width) / 2f, CompassTop, width, CompassHeight);
            HudKit.Panel(rect, new Color32(20, 18, 24, 140), 18);
            float yaw = view.transform.eulerAngles.y;
            string[] names = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
            GUIStyle style = HudKit.Text(16, true, true, TextAnchor.MiddleCenter);
            const float range = 80f;
            for (int i = 0; i < names.Length; i++)
            {
                float delta = Mathf.DeltaAngle(yaw, i * 45f);
                if (Mathf.Abs(delta) > range) continue;
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                Color color = names[i].Length == 1 ? HudKit.Cream : HudKit.CreamDim;
                HudKit.Label(new Rect(x - 20f, rect.y, 40f, rect.height), names[i], style, color);
            }
            // Con el GPS prendido, el rumbo marca por dónde sigue la ruta (violeta) y cuánto falta por la calle.
            var route = Litoral.Client.Map.BigMap.Route;
            if (route.Active && route.Points.Count > 1)
            {
                Vector3 me = player.transform.position;
                int next = 1;
                while (next < route.Points.Count - 1 && new Vector2(route.Points[next].X - me.x, route.Points[next].Z - me.z).magnitude < 6f) next++;
                Vector3 toward = new Vector3(route.Points[next].X, 0f, route.Points[next].Z);
                float heading = Mathf.Atan2(toward.x - me.x, toward.z - me.z) * Mathf.Rad2Deg;
                float delta = Mathf.Clamp(Mathf.DeltaAngle(yaw, heading), -range, range);
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                CompassMark(rect, x, $"▼ GPS {route.Length:0} m", 130f, style, Litoral.Client.Map.BigMap.Violet);
                return;
            }
            // El objetivo: dónde queda y a cuántos metros
            if (Target(out Vector3 target, out string targetName))
            {
                Vector3 me = player.transform.position;
                float heading = Mathf.Atan2(target.x - me.x, target.z - me.z) * Mathf.Rad2Deg;
                float delta = Mathf.Clamp(Mathf.DeltaAngle(yaw, heading), -range, range);
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                float meters = Vector2.Distance(new Vector2(me.x, me.z), new Vector2(target.x, target.z));
                // El reducidor vive acá (y en el minimapa): con su nombre y la distancia.
                string label = $"▼ {targetName.ToUpperInvariant()} {meters:0} m";
                CompassMark(rect, x, label, HudKit.Width(label, style) + 28f, style, HudKit.Orange);
            }
        }

        /// <summary>A dónde ir ahora: el reducidor si llevás algo, si no el kiosco (si está abierto).</summary>
        private bool Target(out Vector3 target, out string name)
        {
            target = default;
            name = null;
            // La misión guiada manda mientras dura: apunta al próximo paso.
            if (MissionOn && mission.Target(out target, out name)) return true;
            if (InParador)
            {
                // En el Parador: Cacho si llevás plata encima; si no, la ruta para volver.
                bool cash = heist != null && heist.Bag != null && heist.Bag.Cash > 0;
                target = cash ? parador.CachoPosition : parador.ExitCenter;
                name = cash ? "Cacho" : "la ruta";
                return true;
            }
            if (heist != null && heist.Bag != null && heist.Bag.Grid.HasLoot && fence != null && fence.isActiveAndEnabled && fence.State != null && !NearShop())
            {
                target = fence.VanPosition;
                name = "reducidor";
                return true;
            }
            if (heist != null && heist.State != null && heist.State.Outcome == HeistOutcome.InProgress && monitor.InCity
                && !heist.State.Started)
            {
                target = ToUnity(heist.Layout.FrontDoorOutside);
                name = "kiosco";
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ objetivo (arriba a la derecha)

        private bool MissionOn => mission != null && mission.Active;

        private void DrawObjective()
        {
            if (MissionOn)
            {
                DrawMission();
                return;
            }
            string text = Objective();
            if (string.IsNullOrEmpty(text)) return;
            const float width = 360f;
            GUIStyle tag = HudKit.Text(16, true, true);
            GUIStyle body = HudKit.Text(18, false, false, TextAnchor.UpperLeft, true);
            float inner = width - 36f;
            float textHeight = HudKit.Height(text, body, inner);
            var rect = new Rect(HudKit.W - Margin - width, Margin, width, 14f + 18f + 6f + textHeight + 14f);
            HudKit.Frame(rect, Color.clear, 10);
            HudKit.Label(new Rect(rect.x + 18f, rect.y + 13f, inner, 18f), "OBJETIVO", tag, HudKit.Orange);
            HudKit.Label(new Rect(rect.x + 18f, rect.y + 38f, inner, textHeight), text, body, HudKit.Cream);
        }

        private bool NearShop() => heist != null && heist.State != null
            && (player.State.Position - heist.Layout.FrontDoorOutside).HorizontalLength < 30f;

        /// <summary>Qué hacer ahora, en una o dos líneas. No repite la franja: la franja dice qué pasa; esto, qué hacer.</summary>
        /// <summary>
        /// La misión guiada (H3.2 parte C), compacta para no pasarse del área (§9.2): una casilla por paso con su tilde,
        /// el paso que se acaba de cumplir (unos segundos, en verde), el que toca y cómo cumplirlo.
        /// </summary>
        private void DrawMission()
        {
            const float width = 360f;
            const float recentSeconds = 3f;
            float inner = width - 36f;
            GUIStyle tag = HudKit.Text(16, true, true);
            GUIStyle count = HudKit.Text(15, true, true, TextAnchor.UpperRight);
            GUIStyle doneStyle = HudKit.Text(16, false, false, TextAnchor.UpperLeft, true);
            GUIStyle nowStyle = HudKit.Text(18, true, false, TextAnchor.UpperLeft, true);
            GUIStyle hintStyle = HudKit.Text(16, false, false, TextAnchor.UpperLeft, true);
            int steps = mission.StepCount;
            int current = mission.State.Step;
            string hint = Urgent() ?? mission.Hint();
            int recent = current - 1;
            bool showRecent = recent >= 0 && Time.time - mission.TickedAt[recent] < recentSeconds;
            string nowLabel = current < steps ? mission.Label(current) : "";
            float textX = 28f;
            float recentHeight = showRecent ? HudKit.Height(mission.Label(recent), doneStyle, inner - textX) + 6f : 0f;
            float nowHeight = HudKit.Height(nowLabel, nowStyle, inner) + 4f;
            float hintHeight = string.IsNullOrEmpty(hint) ? 0f : HudKit.Height(hint, hintStyle, inner) + 4f;
            var rect = new Rect(HudKit.W - Margin - width, Margin, width, 13f + 20f + 8f + 20f + 10f + recentHeight + nowHeight + hintHeight + 12f);
            HudKit.Frame(rect, HudKit.Orange, 10);
            float x = rect.x + 18f;
            HudKit.Label(new Rect(x, rect.y + 13f, inner, 18f), mission.Title + " · MISIÓN GUIADA", tag, HudKit.Orange);
            HudKit.Label(new Rect(x, rect.y + 14f, inner, 18f), $"{Mathf.Min(current, steps)}/{steps}", count, HudKit.CreamDim);

            // Las casillas, una por paso
            float y = rect.y + 41f;
            const float box = 20f, gap = 8f;
            for (int i = 0; i < steps; i++)
            {
                var cell = new Rect(x + i * (box + gap), y, box, box);
                float flash = Mathf.Clamp01(1f - (Time.time - mission.TickedAt[i]) / 1.2f);
                if (flash > 0f) HudKit.Panel(new Rect(cell.x - 4f, cell.y - 4f, box + 8f, box + 8f), new Color(HudKit.Green.r, HudKit.Green.g, HudKit.Green.b, 0.5f * flash), 7);
                if (mission.State.Done(i))
                {
                    HudKit.Panel(cell, HudKit.Green, 4);
                    Tick(cell, HudKit.Dark);
                }
                else
                {
                    Color ring = i == current ? HudKit.Orange : new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, 0.4f);
                    GUI.Box(cell, GUIContent.none, HudKit.RingStyle(ring, 4, 2));
                }
            }
            y += box + 10f;

            // El que se acaba de cumplir, en verde
            if (showRecent)
            {
                var cell = new Rect(x, y + 1f, 18f, 18f);
                HudKit.Panel(cell, HudKit.Green, 4);
                Tick(cell, HudKit.Dark);
                HudKit.Label(new Rect(x + textX, y, inner - textX, recentHeight), mission.Label(recent), doneStyle, HudKit.Green);
                y += recentHeight;
            }
            HudKit.Label(new Rect(x, y, inner, nowHeight), nowLabel, nowStyle, HudKit.Cream);
            y += nowHeight;
            if (hintHeight > 0f) HudKit.Label(new Rect(x, y, inner, hintHeight), hint, hintStyle, HudKit.Orange);
        }

        /// <summary>Una tilde dibujada con dos trazos (la fuente no trae el símbolo).</summary>
        private static void Tick(Rect box, Color color)
        {
            Matrix4x4 saved = GUI.matrix;
            float k = box.width / 18f;
            float ax = box.x + 7f * k, ay = box.y + 13f * k;
            Vector2 a = GUI.matrix.MultiplyPoint3x4(new Vector3(ax, ay, 0f));
            GUIUtility.RotateAroundPivot(45f, a);
            HudKit.Fill(new Rect(ax - 6f * k, ay - 1.25f, 6f * k, 2.5f), color);
            GUI.matrix = saved;
            GUIUtility.RotateAroundPivot(-50f, a);
            HudKit.Fill(new Rect(ax - 1.25f, ay - 1.25f, 11f * k, 2.5f), color);
            GUI.matrix = saved;
        }

        /// <summary>Lo urgente (rendido): manda sobre cualquier otro objetivo.</summary>
        private string Urgent()
        {
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Detained)
                return "Estás esposado: un compañero te puede cortar el arresto (E a tu lado), o le ofrecés coima al policía desde tu cuenta del banco (E).";
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered)
                return "Esperá a que te esposen, o mantené X para bajar las manos y correr.";
            return null;
        }

        private string Objective()
        {
            if (InParador)
                return heist != null && heist.Bag != null && heist.Bag.Cash > 0
                    ? "Guardá la plata con Cacho (C) o comprá equipo en el mercado negro (C o M); ruleta en la timba (R). Para volver, el arco."
                    : "Para volver a la Ciudad, salí a la ruta por el arco y elegí La Ciudad.";
            if (!monitor.InCity) return parador != null && parador.OfferTravel
                ? "Cruzá el Puente para entrar a la Ciudad, o tocá 1 para ir al Parador."
                : "Volvé a la Ciudad cruzando el Puente.";
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered)
                return "Esperá a que te esposen, o mantené X para bajar las manos y correr.";
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Detained)
                return "Estás esposado: un compañero te puede cortar el arresto (E a tu lado), o le ofrecés coima al policía desde tu cuenta del banco (E).";
            // En red (F2) el reducidor todavía no atiende: el golpe cuenta cruzando el Paso.
            bool fenceOpen = fence != null && fence.isActiveAndEnabled;
            if (heist != null && heist.EscapePending)
                return fenceOpen ? "Para que el golpe cuente: cruzá el Paso o vendele lo robado al reducidor." : "Para que el golpe cuente: cruzá el Paso.";
            bool robber = roles.Role != null && roles.Role.IsRobber;
            HeistState state = heist != null ? heist.State : null;
            // F3 parte B: de turno, lo que importa son las alarmas; F3 parte C: y los ladrones cerca.
            if (roles.Role != null && roles.Role.IsPolice)
            {
                var arrestNear = Litoral.Client.Police.ArrestController.Instance;
                Litoral.Net.PoliceView duty = Litoral.Client.Police.PoliceDesk.View;
                if (arrestNear != null && arrestNear.RobberInEarshot())
                    return "Hay un ladrón cerca: F para gritarle \"¡rendite!\"; al rendido se lo esposa con E y al que no, pegado y manteniendo E.";
                Litoral.Net.PoliceView police = Litoral.Client.Police.PoliceDesk.View;
                var barrierNear = Litoral.Client.Police.PassBarrierView.Instance;
                if (barrierNear != null && barrierNear.MenuOpen) return "La barrera cierra el Paso a los ladrones un rato: E para bajarla.";
                string reinforce = police != null && police.ReinforceLeft > 0f
                    ? $" Refuerzo: cobrás más por {Mathf.CeilToInt(police.ReinforceLeft / 60f)} min." : "";
                if (police != null && police.Marks.Count > 0) return "Hay una alarma: mirá la zona en el mapa (M)." + reinforce;
                if (reinforce.Length > 0) return "Respondiste el llamado de refuerzo." + reinforce;
                return police != null && police.Marks.Count > 0
                    ? "Hay una alarma: mirá la zona en el mapa (M)."
                    : police != null && police.ShiftEarnings > 0
                        ? $"Llevás {HudKit.Money(police.ShiftEarnings)} en el turno: se cobra al terminarlo en la mesa de entradas."
                        : "Estás de turno: las alarmas salen en el mapa (M). Terminá el turno en la mesa de entradas.";
            }
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Started && !heist.Mine)
                return robber ? "Otro ladrón está robando el kiosco: esperá a que vuelva a abrir." : "Están robando el kiosco.";
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Started && (NearShop() || !heist.Bag.Grid.HasLoot))
                return state.Police == PoliceState.None ? "Vaciá lo que puedas y salí antes de que llegue la policía." : "Salí y alejate del local.";
            if (robber && heist != null && (heist.Bag.Cash > 0 || heist.Bag.Grid.HasLoot))
                return !heist.Bag.Grid.HasLoot ? "Ya tenés la plata: seguí robando o volvé al Cordón."
                    : fenceOpen ? "Vendele lo robado al reducidor (seguí el rumbo)." : "Llevá lo robado al Cordón: cruzá el Paso.";
            if (!robber) return "Ponete el pasamontañas (mantené P) para poder robar.";
            if (state != null && state.Outcome == HeistOutcome.InProgress) return "Robá el kiosco de la peatonal (seguí el rumbo).";
            if (state != null) return $"El kiosco está cerrado: vuelve a abrir en {Clock(Mathf.Max(0f, state.ReopenTimer))}.";
            return null;
        }

        // ------------------------------------------------------------------ lo que vas juntando (a la derecha, a media altura)

        /// <summary>Anota lo que entra a la mochila: objetos nuevos (con el color de la rareza). El efectivo lo anuncia quien lo da.</summary>
        private void WatchBag()
        {
            Backpack bag = heist != null ? heist.Bag : null;
            if (bag == null) return;
            if (bag != watchedBag)
            {
                watchedBag = bag;
                Count(bag, bagCounts);
                return;
            }
            var now = new Dictionary<string, int>();
            Count(bag, now);
            foreach (GridItem item in bag.Grid.Items)
            {
                string name = item.Item.Name;
                if (!now.TryGetValue(name, out int count)) continue;
                bagCounts.TryGetValue(name, out int before);
                if (count > before)
                {
                    int added = count - before;
                    AddFeed(added > 1 ? $"+ {added} {name}" : "+ " + name, ItemColors.Edge(item.Item.Rarity));
                    bagCounts[name] = count; // una línea por nombre aunque ocupe varias celdas
                }
            }
            bagCounts.Clear();
            foreach (var pair in now) bagCounts[pair.Key] = pair.Value;
        }

        private static void Count(Backpack bag, Dictionary<string, int> into)
        {
            into.Clear();
            foreach (GridItem item in bag.Grid.Items)
            {
                if (item.Item.IsCash) continue;
                into.TryGetValue(item.Item.Name, out int count);
                into[item.Item.Name] = count + item.Count;
            }
        }

        private void AddFeed(string text, Color color)
        {
            feed.Add(new FeedLine(text, color, Time.time));
            if (feed.Count > 8) feed.RemoveAt(0);
        }

        private void DrawFeed()
        {
            GUIStyle style = HudKit.Text(20, true, false, TextAnchor.MiddleRight);
            float right = HudKit.W - Margin;
            float y = HudKit.H * 0.40f;
            int shown = 0;
            for (int i = feed.Count - 1; i >= 0 && shown < FeedLines; i--)
            {
                FeedLine line = feed[i];
                float age = Time.time - line.Time;
                if (age > FeedSeconds) break;
                float alpha = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((FeedSeconds - age) / 0.6f);
                float width = HudKit.Width(line.Text, style);
                var rect = new Rect(right - width - 14f, y, width + 14f, 28f);
                HudKit.Fill(new Rect(rect.x, rect.y + 3f, 4f, 22f), new Color(line.Color.r, line.Color.g, line.Color.b, alpha));
                HudKit.Shadowed(new Rect(rect.x + 14f, rect.y, width, 28f), line.Text, style, new Color(1f, 1f, 1f, alpha));
                y += 32f;
                shown++;
            }
        }

        // ------------------------------------------------------------------ abajo a la izquierda: vida

        private void DrawHealth()
        {
            float y = HudKit.H - Margin - 34f;
            HudKit.Shadowed(new Rect(Margin, y, 200f, 20f), "VOS", HudKit.Text(16, true, true), HudKit.Cream);
            float health = 1f;
            if (custody != null && custody.State != null && custody.Tuning != null)
                health = custody.State.Health / Mathf.Max(custody.Tuning.MaxHealth, 1f);
            HudKit.Bar(new Rect(Margin, y + 24f, 260f, 10f), health, HudKit.Cream, new Color32(20, 18, 24, 153));
        }

        // ------------------------------------------------------------------ abajo al centro: rol, modo, fama y bonos

        /// <summary>F3 parte B: el azul del chip de la policía (más oscuro que el del vecino).</summary>
        private static readonly Color PoliceBlue = new Color32(24, 46, 120, 255);

        private void DrawRoleAndFame()
        {
            CityRole role = roles.Role?.Role ?? (monitor.InCity ? CityRole.Neighbor : CityRole.None);
            string roleName = role == CityRole.Robber ? "LADRÓN" : role == CityRole.Police ? "★ POLICÍA" : role == CityRole.Neighbor ? "VECINO" : InParador ? "◆ ZONA SEGURA" : "SIN ROL";
            Color roleColor = role == CityRole.Robber ? HudKit.Red : role == CityRole.Police ? PoliceBlue : role == CityRole.Neighbor ? HudKit.Blue : InParador ? HudKit.GoodBack : HudKit.Brown;
            GUIStyle chip = HudKit.Text(16, true, true, TextAnchor.MiddleCenter);
            const float h = 34f, gap = 8f;
            FameState state = fame != null ? fame.State : null;
            // Como ladrón, los bonos de la fama (venta al reducidor y botín extra); como vecino no hay nada que mostrar.
            string[] chips = state != null && fame.RobberInCity
                ? new[] { $"VENTA +{fame.SaleBonusPercent} %", $"BOTÍN +{fame.ExtraLootPercent} %" }
                : new string[0];
            // De turno (F3 parte B): lo ganado en el turno, que se cobra en la mesa de entradas.
            Litoral.Net.PoliceView police = Litoral.Client.Red.NetClientHost.Instance?.Police;
            if (role == CityRole.Police && police != null) chips = new[] { "TURNO " + HudKit.Money(police.ShiftEarnings) };
            string mode = state == null || state.Solo ? "SOLO" : state.GroupSize == 2 ? "PAREJA" : "GRUPO";
            // F3 parte E: en red, el grupo de ahora (la fama arrancó según el grupo al ponerse el pasamontañas).
            Litoral.Net.CrewView crew = Crew;
            if (crew != null) mode = crew.GroupSize <= 1 ? "SOLO" : $"GRUPO {crew.GroupSize}/{FameTuning.FullGroup}";

            float roleWidth = HudKit.Width(roleName, chip) + 24f;
            float modeWidth = HudKit.Width(mode, chip) + 24f;
            float fameWidth = HudKit.Width("FAMA", chip) + 24f + 8f + FameTuning.MaxLevel * 15f;
            float total = roleWidth;
            if (state != null)
            {
                total += gap + modeWidth + gap + fameWidth;
                foreach (string c in chips) total += gap + HudKit.Width(c, chip) + 24f;
            }
            float x = (HudKit.W - total) / 2f;
            float y = HudKit.H - Margin - h;
            StatusRow = new Rect(x, y, total, h);

            HudKit.Panel(new Rect(x, y, roleWidth, h), roleColor, 6);
            HudKit.Label(new Rect(x, y, roleWidth, h), roleName, chip, HudKit.Cream);
            if (state == null) return;
            x += roleWidth + gap;
            HudKit.Panel(new Rect(x, y, modeWidth, h), HudKit.Card, 6);
            HudKit.Label(new Rect(x, y, modeWidth, h), mode, chip, HudKit.Cream);
            x += modeWidth + gap;

            var fameRect = new Rect(x, y, fameWidth, h);
            HudKit.Panel(fameRect, HudKit.Card, 6);
            HudKit.Label(new Rect(x + 12f, y, 60f, h), "FAMA", HudKit.Text(16, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            float boxes = x + 12f + HudKit.Width("FAMA", chip) + 8f;
            for (int i = 0; i < FameTuning.MaxLevel; i++)
            {
                var box = new Rect(boxes + i * 15f, y + 11f, 12f, 12f);
                HudKit.Panel(box, HudKit.Orange, 2);
                if (i >= state.Level) HudKit.Panel(new Rect(box.x + 2f, box.y + 2f, 8f, 8f), HudKit.Dark, 1);
            }
            // Cuánto falta para el próximo nivel: una línea fina al pie
            HudKit.Bar(new Rect(fameRect.x + 8f, fameRect.yMax - 5f, fameRect.width - 16f, 3f), fame.Progress, HudKit.Orange, new Color(1f, 1f, 1f, 0.12f));
            x += fameWidth + gap;

            foreach (string c in chips)
            {
                float w = HudKit.Width(c, chip) + 24f;
                bool zero = c.Contains("+0 %");
                HudKit.Panel(new Rect(x, y, w, h), zero ? HudKit.Card : HudKit.Orange, 6);
                HudKit.Label(new Rect(x, y, w, h), c, chip, zero ? HudKit.CreamDim : HudKit.Dark);
                x += w + gap;
            }
        }

        // ------------------------------------------------------------------ abajo a la derecha: plata, cuenta y ranuras

        private void DrawSlots()
        {
            const float slot = 56f, bagWidth = 96f, gap = 8f;
            float right = HudKit.W - Margin;
            float y = HudKit.H - Margin - slot;
            GUIStyle number = HudKit.Text(16, true, true);
            GUIStyle name = HudKit.Text(16, true, true, TextAnchor.UpperRight);

            // Mochila (Tab): cuántos lugares usás
            Backpack bag = heist != null ? heist.Bag : null;
            var bagRect = new Rect(right - bagWidth, y, bagWidth, slot);
            HudKit.Panel(bagRect, HudKit.Card, 8);
            HudKit.Label(new Rect(bagRect.x + 10f, bagRect.y + 6f, bagWidth - 20f, 20f), "MOCHILA", number, HudKit.Cream);
            HudKit.Label(new Rect(bagRect.x + 10f, bagRect.yMax - 26f, 40f, 20f), "TAB", number, HudKit.CreamDim);
            string used = bag != null ? $"{bag.Grid.UsedCells}/{bag.Grid.Width * bag.Grid.Height}" : "";
            HudKit.Label(new Rect(bagRect.x + 10f, bagRect.yMax - 26f, bagWidth - 20f, 20f), used, name, HudKit.Cream);

            // Ranuras de armas y herramientas: vacías hasta que lleguen (H5)
            float x = bagRect.x;
            for (int i = 4; i >= 1; i--)
            {
                x -= slot + gap;
                var rect = new Rect(x, y, slot, slot);
                HudKit.Panel(rect, HudKit.InkSoft, 8);
                HudKit.Label(new Rect(rect.x + 7f, rect.y + 5f, 20f, 18f), i.ToString(), number, HudKit.CreamDim);
            }

            // La plata: el efectivo encima (sucio) y, si la tenés, la cuenta del banco (limpia). Un solo bloque.
            if (bag == null) return;
            bool account = bank != null && bank.State != null && bank.State.Account.IsOpen;
            GUIStyle tag = HudKit.Text(16, true, true, TextAnchor.MiddleLeft);
            GUIStyle value = HudKit.Text(22, true, false, TextAnchor.MiddleRight);
            string cash = HudKit.Money(bag.Cash);
            string balance = account ? HudKit.Money(bank.State.Account.Balance) : null;
            float width = 96f + Mathf.Max(HudKit.Width(cash, value), account ? HudKit.Width(balance, value) : 0f) + 32f;
            float rows = account ? 2f : 1f;
            var card = new Rect(right - width, y - gap - rows * 34f - 8f, width, rows * 34f + 8f);
            HudKit.Panel(card, HudKit.Card, 8);
            HudKit.Label(new Rect(card.x + 16f, card.y + 4f, 90f, 34f), "EFECTIVO", tag, HudKit.CreamDim);
            HudKit.Label(new Rect(card.x + 16f, card.y + 4f, width - 32f, 34f), cash, value, HudKit.Orange);
            if (!account) return;
            HudKit.Label(new Rect(card.x + 16f, card.y + 38f, 90f, 34f), "CUENTA", tag, HudKit.CreamDim);
            HudKit.Label(new Rect(card.x + 16f, card.y + 38f, width - 32f, 34f), balance, value, HudKit.Cream);
        }

        // ------------------------------------------------------------------ la única barra de acción (abajo al centro)

        private void DrawLongAction()
        {
            string label = null;
            float progress = 0f;
            Color fill = HudKit.Orange;
            PlayerRole role = roles.Role;
            if (custody != null && custody.State != null && custody.State.HoldInProgress)
            {
                label = custody.State.Status == CustodyStatus.Free ? "LEVANTANDO LAS MANOS…" : "BAJANDO LAS MANOS…";
                progress = custody.State.HoldProgress;
            }
            else if (role != null && role.MaskInProgress)
            {
                label = role.MaskOn ? "SACÁNDOTE EL PASAMONTAÑAS…" : "PONIÉNDOTE EL PASAMONTAÑAS…";
                progress = role.MaskProgress;
            }
            else if (heist != null && heist.State != null && heist.State.Active != null)
            {
                label = HeistHud.ActionName(heist.State.ActiveAction).ToUpperInvariant() + "…";
                progress = heist.State.Active.Progress;
            }
            else if (fence != null && fence.State != null && fence.State.Collect != null && fence.State.Collect.Active)
            {
                label = "JUNTANDO LA PLATA…";
                progress = fence.State.Collect.Progress;
            }
            else if (bank != null && bank.State != null && bank.State.Withdrawing != null && bank.State.Withdrawing.Active)
            {
                label = "EL CAJERO CUENTA LA PLATA…";
                progress = bank.State.Withdrawing.Progress;
            }
            if (label == null) return;
            const float width = 340f;
            float x = (HudKit.W - width) / 2f;
            float y = HudKit.H * 0.76f;
            HudKit.Shadowed(new Rect(x - 100f, y, width + 200f, 22f), label, HudKit.Text(18, true, true, TextAnchor.UpperCenter), HudKit.Cream);
            HudKit.Bar(new Rect(x, y + 28f, width, 10f), progress, fill, new Color32(20, 18, 24, 170));
        }

        private static string Clock(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
