using System.Collections.Generic;
using Litoral.Client.Banking;
using Litoral.Client.Characters;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Trash;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Navigation;
using Litoral.Simulation.Trash;
using Litoral.Client.Pruebas;
using UnityEngine;

namespace Litoral.Client.Map
{
    /// <summary>
    /// Mapa grande (M), a pantalla completa y con el norte arriba, como el minimapa. A la izquierda los lugares por
    /// categoría, con buscador y datos en vivo; al pasar el mouse se marcan en el mapa y con un clic se abre su ficha.
    /// Capas que se recuerdan, zoom con la rueda hacia el mouse, arrastre con inercia, clic derecho marca un destino
    /// y el GPS arma la ruta por las calles (también en el minimapa y en el rumbo). No pausa: el juego es online.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class BigMap : MonoBehaviour
    {
        public const KeyCode MapKey = KeyCode.M;
        public const KeyCode ClearKey = KeyCode.Delete;

        public enum Category { Shops, Money, Police, Trash, Exits }

        public sealed class Place
        {
            public string Name;
            public Category Kind;
            public string Letter;
            public string Description;
            public System.Func<Vector3> Position;
            public System.Func<string> Status;
            public System.Func<bool> Dim;
            public List<(string name, ItemRarity rarity)> Loot = new List<(string, ItemRarity)>();
            public TrashBin Bin;
        }

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private Transform neighborhood;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private HeistSettings heistSettings;
        [SerializeField] private FenceController fence;
        [SerializeField] private BankController bank;
        [SerializeField] private StreetSettings streets;
        [SerializeField] private TrashController trash;
        [SerializeField] private TrashSettings trashSettings;
        [SerializeField] private Litoral.Client.Parador.ParadorController parador;

        // Las mismas medidas que el minimapa (Pantalla de juego)
        [SerializeField] private float avenueWest = 360f;
        [SerializeField] private float parkWest = 384f;
        [SerializeField] private float cliffWest = 424f;
        [SerializeField] private float walkWest = 444f;
        [SerializeField] private float riverWest = 458f;
        [SerializeField] private Vector2 bridgeZ = new Vector2(392f, 410f);
        [SerializeField] private Vector2 walkwayZ = new Vector2(180f, 195f);
        [SerializeField] private float cityNorth = 375f;

        public static readonly Color Violet = new Color32(156, 102, 242, 255);
        private static readonly string[] LayerNames = { "Comercios", "Plata", "Policía", "Basura", "Salidas", "Nombres de calles" };
        private static readonly Color[] LayerColors =
        {
            new Color32(216, 85, 58, 255), new Color32(107, 212, 138, 255), new Color32(124, 160, 232, 255),
            new Color32(90, 160, 96, 255), new Color32(242, 161, 74, 255), new Color32(244, 241, 234, 255),
        };

        // Nombres inventados de las calles (de oeste a este y de sur a norte)
        private static readonly string[] NorthSouth = { "Calle Ceibo", "Calle Camalote", "Calle Surubí", "Calle de los Sauces", "Avenida Costanera" };
        private static readonly string[] EastWest = { "Calle Timbó", "Calle Lapacho", "Peatonal del Río", "Calle Jacarandá", "Bulevar Norte" };

        private readonly List<Place> places = new List<Place>();
        private readonly bool[] layers = new bool[6];
        private StreetGraph graph;
        private Vector3 pass;

        private Vector2 center = new Vector2(330f, 200f); // metros (x, z) en el medio de la vista
        private float zoom = 1.2f;                         // píxeles virtuales por metro
        private Vector2 velocity;
        private bool dragging;
        private Vector2 dragStart;
        private bool dragMoved;
        private Place selected;
        private Place hovered;
        private string search = "";
        private Vector2 listScroll;
        private string arrivedAt;

        public static BigMap Instance { get; private set; }

        /// <summary>La ruta del GPS (vacía si no hay destino).</summary>
        public static readonly GpsRoute Route = new GpsRoute();

        /// <summary>Nombre del destino (el lugar o "Punto marcado").</summary>
        public static string RouteName { get; private set; }

        public bool IsOpen => ModalUi.Overlay && open;
        private bool open;

        public bool Hidden { get; set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Demo grabada: mueve el "mouse" dibujado sobre el mapa (coordenadas virtuales).</summary>
        public Vector2? DemoMouse { get; set; }

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < layers.Length; i++) layers[i] = PlayerPrefs.GetInt("mapa.capa." + i, 1) == 1;
            Route.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BuildGraph();
            BuildPlaces();
        }

        // ------------------------------------------------------------------ lugares

        private Transform Mark(string name)
        {
            foreach (Transform child in neighborhood.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            return null;
        }

        private void BuildGraph()
        {
            graph = StreetGraph.Grid(streets.StreetXs, streets.StreetZs, 0f);
            Transform a = Mark("Paso_A"), b = Mark("Paso_B");
            pass = a != null && b != null ? (a.position + b.position) / 2f : new Vector3(560f, 9f, 401f);
            // El Puente: de la Avenida Costanera (en el borde norte) al Paso.
            int corner = graph.Nearest(new Vec3(372f, 0f, 367.5f));
            int bridgeFoot = graph.Add(new Vec3(372f, 0f, (bridgeZ.x + bridgeZ.y) / 2f));
            int passNode = graph.Add(pass.ToSimulation());
            graph.Link(corner, bridgeFoot);
            graph.Link(bridgeFoot, passNode);
        }

        private void BuildPlaces()
        {
            // Comercios
            Transform kioskMark = Mark("Comercio_1_Kiosco");
            var kiosk = new Place
            {
                Name = "Kiosco", Kind = Category.Shops, Letter = "K",
                Description = "Abierto hasta tarde. Caja, vitrinas, un gabinete y la caja fuerte en el depósito.",
                Position = () => heist != null && heist.State != null ? ToUnity(heist.Layout.FrontDoorOutside) : kioskMark.position,
                Status = KioskStatus,
            };
            if (heistSettings != null)
            {
                var seen = new HashSet<string>();
                foreach (HeistSettings.FixtureLoot loot in heistSettings.Loot)
                {
                    if (loot.Cash > 0 && seen.Add("Efectivo")) kiosk.Loot.Add(("Efectivo", ItemRarity.Common));
                    foreach (HeistSettings.ItemData item in loot.Items)
                        if (seen.Add(item.Name)) kiosk.Loot.Add((item.Name, item.Rarity));
                }
            }
            places.Add(kiosk);
            AddClosedShop("Comercio_2_Almacen", "Almacén", "A", "Almacén de barrio, de los de antes. Atiende el dueño.");
            AddClosedShop("Comercio_3_Farmacia", "Farmacia", "F", "Farmacia de turno, con vidriera grande sobre la vereda.");
            AddClosedShop("Comercio_4_Electro", "Electro", "E", "Electrodomésticos y celulares. Vidrieras con rejas.");
            AddClosedShop("Comercio_6_Bar", "Bar", "B", "Bar de esquina con mesas afuera. Mucha gente mirando.");

            // Plata
            if (bank != null)
            {
                places.Add(new Place
                {
                    Name = "Banco Ribereño", Kind = Category.Money, Letter = "$",
                    Description = "Como vecino se abre la cuenta ($ 5.000) y el cajero da plata de la cuenta. La cuenta se carga lavando.",
                    Position = () => bank.EntrancePosition,
                    Status = () => bank.State != null && bank.State.Account.IsOpen ? "Tenés cuenta: " + BankController.Money(bank.State.Account.Balance) : "Sin cuenta todavía",
                });
            }
            if (fence != null)
            {
                places.Add(new Place
                {
                    Name = "Reducidor", Kind = Category.Money, Letter = "R",
                    Description = "Compra lo robado, solo a ladrones. Paga según tu fama. Atiende en un furgón y se muda cada tanto.",
                    Position = () => fence.VanPosition,
                    Status = () => fence.State == null ? "" : "Se muda en " + Clock(fence.State.RelocateTimer),
                });
            }

            // Policía
            Transform station = Mark("Comisaria");
            if (station != null)
            {
                places.Add(new Place
                {
                    Name = "Comisaría", Kind = Category.Police, Letter = "C",
                    Description = "Acá se anotan los policías (hasta 4 por ciudad). Si te agarran, terminás acá.",
                    Position = () => station.position,
                    Status = () =>
                    {
                        Litoral.Net.PoliceView police = Litoral.Client.Police.PoliceDesk.View;
                        if (police == null) return "La policía se juega en red";
                        return police.OnDutyCount == 0 ? $"Sin policías de turno (cupo {police.Slots})" : $"{police.OnDutyCount} de {police.Slots} de turno";
                    },
                });
            }

            // Basura
            if (trash != null && trash.State != null)
            {
                for (int i = 0; i < trash.State.Bins.Count; i++)
                {
                    TrashBin bin = trash.State.Bins[i];
                    var place = new Place
                    {
                        Name = "Contenedor de basura", Kind = Category.Trash, Letter = null, Bin = bin,
                        Description = "Cualquiera lo revisa, vecino o ladrón, sin alarma. Se vuelve a llenar a los 10 minutos.",
                        Position = () => new Vector3(bin.Position.X, bin.Position.Y, bin.Position.Z),
                        Status = () => bin.HasLoot ? (bin.Touched ? "Le queda algo" : "Lleno") : "Vacío · se llena en " + TrashController.Clock(trash.SecondsToRefill(bin)),
                        Dim = () => !bin.HasLoot,
                    };
                    if (trashSettings != null)
                    {
                        foreach (TrashSettings.LootData loot in trashSettings.Loot) place.Loot.Add((loot.Name, loot.Rarity));
                    }
                    places.Add(place);
                }
            }

            // Salidas
            places.Add(new Place
            {
                Name = "El Paso", Kind = Category.Exits, Letter = "S",
                Description = "La salida de la Ciudad por el Puente. Cruzarlo con vida termina el golpe y te saca del cerco.",
                Position = () => pass,
                Status = () => "Salida al Cordón",
            });
        }

        private void AddClosedShop(string mark, string name, string letter, string description)
        {
            Transform t = Mark(mark);
            if (t == null) return;
            places.Add(new Place
            {
                Name = name, Kind = Category.Shops, Letter = letter, Description = description,
                Position = () => t.position, Status = () => "Cerrado por ahora (llega más adelante)", Dim = () => true,
            });
        }

        private string KioskStatus()
        {
            HeistState state = heist != null ? heist.State : null;
            if (state == null) return "";
            if (state.Outcome == HeistOutcome.InProgress) return state.Started ? "Lo están robando" : "Se puede robar";
            if (state.ReadyToReopen) return "Se puede robar";
            return "Cerrado · vuelve a abrir en " + Clock(Mathf.Max(0f, state.ReopenTimer)) + " (cuando te alejes)";
        }

        // ------------------------------------------------------------------ teclado y GPS

        private void Update()
        {
            if (Hidden) return;
            if (Input.GetKeyDown(MapKey))
            {
                if (open) Close();
                else if (keyboard.Active && !ModalUi.Open && parador != null && parador.InParador)
                    Say("EL MAPA ES DE LA CIUDAD", "Acá en el Parador: Cacho en la barra y la ruta saliendo por el arco.");
                else if (keyboard.Active && !ModalUi.Open) Open();
            }
            else if (open && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
            if (Input.GetKeyDown(ClearKey) && Route.Active)
            {
                Route.Clear();
                Say("RUTA BORRADA", "El GPS ya no marca ningún destino.");
            }
            FollowRoute();
            if (open && !dragging && velocity.sqrMagnitude > 1f)
            {
                center -= new Vector2(velocity.x, -velocity.y) / zoom * Time.unscaledDeltaTime;
                velocity *= Mathf.Exp(-5f * Time.unscaledDeltaTime);
            }
        }

        public void Open()
        {
            open = true;
            ModalUi.Overlay = true;
            Vector3 me = player.transform.position;
            center = new Vector2(me.x, me.z);
            velocity = Vector2.zero;
        }

        public void Close()
        {
            open = false;
            ModalUi.Overlay = false;
            dragging = false;
            DemoMouse = null;
        }

        private void OnDisable()
        {
            if (open) ModalUi.Overlay = false;
        }

        private void FollowRoute()
        {
            if (!Route.Active) return;
            Vec3 me = player.State.Position;
            if (Route.Arrived(me, 8f))
            {
                Route.Clear();
                Say("LLEGASTE", RouteName + ". El GPS se apagó.");
                return;
            }
            if (!Route.Follow(me, 14f)) Route.Plan(graph, me, Route.Target);
        }

        /// <summary>Marca un destino y arma la ruta por las calles.</summary>
        public void SetDestination(Vector3 where, string name)
        {
            RouteName = name;
            Route.Plan(graph, player.State.Position, where.ToSimulation());
            Say("GPS · " + name.ToUpperInvariant(), $"Seguí la línea violeta: {Mathf.RoundToInt(Route.Length)} m por la calle.");
        }

        public void Say(string title, string text)
        {
            MessageTitle = title;
            MessageText = text;
            MessageTime = Time.time;
        }

        // ------------------------------------------------------------------ dibujo

        private Rect mapArea;
        private const float ListWidth = 340f;

        private Vector2 ToScreen(Vector3 world) =>
            new Vector2(mapArea.center.x + (world.x - center.x) * zoom, mapArea.center.y - (world.z - center.y) * zoom);

        private Vector2 ToScreen(float x, float z) => ToScreen(new Vector3(x, 0f, z));

        private Vector3 ToWorld(Vector2 screen) =>
            new Vector3(center.x + (screen.x - mapArea.center.x) / zoom, 0f, center.y - (screen.y - mapArea.center.y) / zoom);

        private Vector2 Mouse => DemoMouse ?? Event.current.mousePosition;

        private void OnGUI()
        {
            if (Hidden || !open) return;
            GUI.depth = -5;
            HudKit.Begin();
            HudKit.Fill(new Rect(0, 0, HudKit.W, HudKit.H), new Color32(16, 15, 20, 255));
            mapArea = new Rect(ListWidth + 36f, 74f, HudKit.W - ListWidth - 60f, HudKit.H - 120f);

            hovered = null;
            DrawGround();
            DrawGpsLine(mapArea, ToScreen, 6f);
            DrawAlarms();
            DrawPlaces();
            DrawCrew();
            DrawPlayer();
            if (Route.Active) DrawFlag(ToScreen(ToUnity(Route.Target)));
            if (layers[5] && zoom >= 1.6f) DrawStreetNames();
            DrawList();
            DrawTop();
            DrawZoomButtons();
            if (selected != null) DrawCard(selected);
            HandleInput(Event.current);
            if (DemoMouse != null) DrawCursor(DemoMouse.Value);
        }

        private void Fill(float x0, float x1, float z0, float z1, Color color)
        {
            Vector2 a = ToScreen(x0, z1), b = ToScreen(x1, z0);
            var rect = Rect.MinMaxRect(Mathf.Max(a.x, mapArea.xMin), Mathf.Max(a.y, mapArea.yMin),
                Mathf.Min(b.x, mapArea.xMax), Mathf.Min(b.y, mapArea.yMax));
            if (rect.width > 0f && rect.height > 0f) HudKit.Fill(rect, color);
        }

        private void DrawGround()
        {
            HudKit.Fill(mapArea, new Color32(216, 208, 190, 255));
            Fill(-400f, 3000f, -600f, 1200f, new Color32(233, 226, 211, 255));
            // Manzanas especiales: la plaza, la playa de estacionamiento y los silos
            Fill(105f, 180f, 15f, 90f, new Color32(176, 205, 146, 255));
            Fill(105f, 180f, 285f, 360f, new Color32(214, 211, 204, 255));
            Fill(285f, 360f, 285f, 360f, new Color32(196, 190, 180, 255));
            Color street = Color.white;
            foreach (float x in streets.StreetXs)
            {
                if (x > avenueWest) continue;
                Fill(x - 7.5f, x + 7.5f, -60f, cityNorth + 60f, street);
            }
            foreach (float z in streets.StreetZs)
            {
                bool walkway = z > walkwayZ.x && z < walkwayZ.y;
                Fill(-60f, avenueWest, z - 7.5f, z + 7.5f, walkway ? new Color32(238, 214, 170, 255) : street);
            }
            Fill(avenueWest, parkWest, -600f, 1200f, street);
            Fill(parkWest, cliffWest, -600f, 1200f, new Color32(169, 201, 138, 255));
            Fill(cliffWest, walkWest, -600f, 1200f, new Color32(127, 165, 106, 255));
            Fill(walkWest, riverWest, -600f, 1200f, new Color32(216, 201, 168, 255));
            Fill(riverWest, 3000f, -600f, 1200f, new Color32(111, 163, 199, 255));
            Fill(parkWest, 3000f, bridgeZ.x, bridgeZ.y, new Color32(201, 198, 192, 255));
            // Línea del Paso
            Fill(pass.x - 1.5f, pass.x + 1.5f, bridgeZ.x - 2f, bridgeZ.y + 2f, LayerColors[4]);
            // Marco
            HudKit.Panel(new Rect(mapArea.x - 3f, mapArea.y - 3f, mapArea.width + 6f, 3f), new Color32(255, 255, 255, 40), 1);
        }

        /// <summary>La ruta del GPS en violeta, de puntos pegados (sirve para el mapa grande y el minimapa).</summary>
        public static void DrawGpsLine(Rect clip, System.Func<Vector3, Vector2> project, float width)
        {
            if (!Route.Active) return;
            Texture2D white = HudKit.Solid(Color.white);
            Color previous = GUI.color;
            GUI.color = Violet;
            float step = Mathf.Max(1.5f, width * 0.45f);
            for (int i = 1; i < Route.Points.Count; i++)
            {
                Vector2 a = project(ToUnity(Route.Points[i - 1]));
                Vector2 b = project(ToUnity(Route.Points[i]));
                float length = Vector2.Distance(a, b);
                int dots = Mathf.Max(1, Mathf.CeilToInt(length / step));
                for (int k = 0; k <= dots; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / (float)dots);
                    if (!clip.Contains(p)) continue;
                    GUI.DrawTexture(new Rect(p.x - width / 2f, p.y - width / 2f, width, width), white);
                }
            }
            GUI.color = previous;
        }

        private bool Visible(Place place) =>
            layers[(int)place.Kind] && (search.Length == 0 || Matches(place));

        private bool Matches(Place place) =>
            Fold(place.Name).Contains(Fold(search)) || Fold(LayerNames[(int)place.Kind]).Contains(Fold(search));

        private static string Fold(string text) =>
            text.ToLowerInvariant().Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u');

        private void DrawPlaces()
        {
            Place top = null;
            foreach (Place place in places)
            {
                if (!Visible(place)) continue;
                Vector2 p = ToScreen(place.Position());
                if (!mapArea.Contains(p)) continue;
                float size = place.Kind == Category.Trash ? 14f : 26f;
                if (Vector2.Distance(Mouse, p) < size * 0.7f && mapArea.Contains(Mouse)) top = place;
            }
            hovered = top ?? listHover;
            foreach (Place place in places)
            {
                if (!Visible(place)) continue;
                Vector2 p = ToScreen(place.Position());
                if (!mapArea.Contains(p)) continue;
                bool hot = place == hovered || place == selected;
                bool dim = place.Dim != null && place.Dim();
                float size = (place.Kind == Category.Trash ? 14f : 26f) * (hot ? 1.35f : 1f);
                Color color = LayerColors[(int)place.Kind];
                if (place.Kind == Category.Money && place.Letter == "R") color = new Color32(64, 132, 214, 255);
                if (dim) color = Color.Lerp(color, new Color32(120, 118, 112, 255), 0.6f);
                if (hot) HudKit.Panel(new Rect(p.x - size / 2f - 5f, p.y - size / 2f - 5f, size + 10f, size + 10f), new Color(1f, 1f, 1f, 0.35f), (int)(size / 2f + 5f));
                HudKit.Panel(new Rect(p.x - size / 2f - 2f, p.y - size / 2f - 2f, size + 4f, size + 4f), Color.white, (int)(size / 2f + 2f));
                HudKit.Panel(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), color, (int)(size / 2f));
                if (place.Letter != null)
                    HudKit.Label(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), place.Letter,
                        HudKit.Text(hot ? 17 : 14, true, true, TextAnchor.MiddleCenter), Color.white);
                bool named = hot || (zoom >= 2.2f && place.Kind != Category.Trash);
                if (named)
                {
                    GUIStyle style = HudKit.Text(13, true, true);
                    float w = HudKit.Width(place.Name, style) + 14f;
                    var rect = new Rect(p.x + size / 2f + 6f, p.y - 11f, w, 22f);
                    HudKit.Panel(rect, new Color32(20, 18, 24, 215), 6);
                    HudKit.Label(new Rect(rect.x + 7f, rect.y + 3f, w, 18f), place.Name, style, HudKit.Cream);
                }
            }
        }

        /// <summary>
        /// F3 parte B: de turno, las marcas de alarma (un círculo en la zona, no el lugar exacto) y el registro de la radio.
        /// </summary>
        private void DrawAlarms()
        {
            Litoral.Net.PoliceView police = Litoral.Client.Police.PoliceDesk.View;
            if (police == null || !police.OnDuty) return;
            double now = Litoral.Client.Red.NetClientHost.Instance.ServerTime;
            foreach (Litoral.Simulation.Police.AlarmMark mark in police.Marks)
            {
                Vector3 center = ToUnity(mark.Center);
                Vector2 c = ToScreen(center);
                float r = Vector2.Distance(c, ToScreen(center + Vector3.right * mark.Radius));
                float blink = 0.22f + 0.1f * Mathf.Sin(Time.unscaledTime * 4f);
                HudKit.Panel(new Rect(c.x - r - 2f, c.y - r - 2f, 2f * r + 4f, 2f * r + 4f), new Color(0.85f, 0.12f, 0.1f, 0.75f), (int)(r + 2f));
                HudKit.Panel(new Rect(c.x - r, c.y - r, 2f * r, 2f * r), new Color(0.95f, 0.25f, 0.18f, blink + 0.25f), (int)r);
                string text = $"ALARMA · {mark.Place} · hace {Clock((float)(now - mark.Time))}";
                GUIStyle style = HudKit.Text(13, true, true);
                float w = HudKit.Width(text, style) + 14f;
                var rect = new Rect(c.x - w / 2f, c.y - r - 28f, w, 22f);
                HudKit.Panel(rect, new Color32(120, 20, 16, 230), 6);
                HudKit.Label(new Rect(rect.x + 7f, rect.y + 3f, w, 18f), text, style, Color.white);
            }
            // El registro: lo último que pasó por la radio, abajo a la derecha del mapa.
            if (police.Log.Count == 0) return;
            int lines = Mathf.Min(5, police.Log.Count);
            var panel = new Rect(mapArea.xMax - 470f, mapArea.yMax - 46f - lines * 24f, 456f, 34f + lines * 24f);
            HudKit.Panel(panel, new Color32(14, 22, 48, 230), 8);
            HudKit.Label(new Rect(panel.x + 12f, panel.y + 8f, 300f, 20f), "RADIO DE LA POLICÍA", HudKit.Text(14, true, true), HudKit.Sky);
            for (int i = 0; i < lines; i++)
            {
                (double time, string line) = police.Log[police.Log.Count - 1 - i];
                HudKit.Label(new Rect(panel.x + 12f, panel.y + 32f + i * 24f, 432f, 22f), $"hace {Clock((float)(now - time))}  ·  {line}",
                    HudKit.Text(14, false), HudKit.Cream);
            }
        }

        /// <summary>F3 parte E: los del grupo, en verde con su nombre.</summary>
        private void DrawCrew()
        {
            var host = Litoral.Client.Red.NetClientHost.Instance;
            Litoral.Net.CrewView crew = host != null && host.Joined ? host.Crew : null;
            if (crew == null || crew.Members.Count <= 1) return;
            GUIStyle style = HudKit.Text(13, true, true);
            foreach (Litoral.Client.Red.NetClientHost.RemoteInfo other in host.Others)
            {
                if (!crew.InGroup(other.Id)) continue;
                Vector2 c = ToScreen(other.Position);
                if (!mapArea.Contains(c)) continue;
                HudKit.Panel(new Rect(c.x - 10f, c.y - 10f, 20f, 20f), Color.white, 10);
                HudKit.Panel(new Rect(c.x - 8f, c.y - 8f, 16f, 16f), HudKit.Green, 8);
                string name = "◆ " + host.NameOf(other.Id);
                float w = HudKit.Width(name, style) + 14f;
                var rect = new Rect(c.x - w / 2f, c.y - 36f, w, 22f);
                HudKit.Panel(rect, new Color32(20, 70, 36, 230), 6);
                HudKit.Label(new Rect(rect.x + 7f, rect.y + 3f, w, 18f), name, style, Color.white);
            }
        }

        private void DrawPlayer()
        {
            Vector2 p = ToScreen(player.transform.position);
            if (!mapArea.Contains(p)) return;
            if (arrow == null) arrow = MakeTriangle();
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(player.State.FacingYaw, p * HudKit.Scale);
            GUI.DrawTexture(new Rect(p.x - 12f, p.y - 14f, 24f, 28f), arrow);
            GUI.matrix = previous;
        }

        private void DrawFlag(Vector2 p)
        {
            if (!mapArea.Contains(p)) return;
            HudKit.Fill(new Rect(p.x - 1.5f, p.y - 26f, 3f, 26f), Color.white);
            HudKit.Panel(new Rect(p.x, p.y - 26f, 18f, 12f), Violet, 2);
            HudKit.Panel(new Rect(p.x - 5f, p.y - 3f, 10f, 6f), new Color(0f, 0f, 0f, 0.4f), 3);
        }

        private void DrawStreetNames()
        {
            GUIStyle style = HudKit.Text(12, true, true);
            float[] xs = streets.StreetXs, zs = streets.StreetZs;
            for (int i = 0; i < xs.Length && i < NorthSouth.Length; i++)
            {
                for (int j = 0; j + 1 < zs.Length; j++)
                {
                    float z = (zs[j] + zs[j + 1]) / 2f;
                    StreetLabel(ToScreen(xs[i], z), NorthSouth[i], style);
                }
            }
            for (int j = 0; j < zs.Length && j < EastWest.Length; j++)
            {
                for (int i = 0; i + 1 < xs.Length; i++)
                {
                    float x = (xs[i] + xs[i + 1]) / 2f;
                    StreetLabel(ToScreen(x, zs[j]), EastWest[j], style);
                }
            }
        }

        private void StreetLabel(Vector2 p, string name, GUIStyle style)
        {
            float w = HudKit.Width(name, style) + 12f;
            var rect = new Rect(p.x - w / 2f, p.y - 9f, w, 18f);
            if (!mapArea.Contains(rect.min) || !mapArea.Contains(rect.max)) return;
            HudKit.Panel(rect, new Color32(255, 255, 255, 225), 9);
            HudKit.Label(rect, name, HudKit.Text(12, true, true, TextAnchor.MiddleCenter), new Color32(70, 66, 60, 255));
        }

        // ------------------------------------------------------------------ lista, capas, botones y ficha

        private Place listHover;

        private void DrawList()
        {
            var panel = new Rect(20f, 20f, ListWidth, HudKit.H - 40f);
            HudKit.Panel(panel, new Color32(30, 28, 36, 255), 12);
            HudKit.Label(new Rect(panel.x + 18f, panel.y + 16f, 300f, 30f), "MAPA", HudKit.Text(24, true), HudKit.Cream);
            HudKit.Label(new Rect(panel.x + 100f, panel.y + 24f, 230f, 18f), "M o Esc cierra · el juego sigue", HudKit.Text(12, false, true), HudKit.CreamDim);

            // Buscador
            var box = new Rect(panel.x + 16f, panel.y + 56f, panel.width - 32f, 32f);
            HudKit.Panel(box, new Color32(255, 255, 255, 22), 8);
            if (search.Length == 0) HudKit.Label(new Rect(box.x + 12f, box.y + 7f, 280f, 18f), "Buscar un lugar…", HudKit.Text(14, false, true), HudKit.CreamDim);
            GUI.SetNextControlName("buscador");
            search = GUI.TextField(new Rect(box.x + 10f, box.y + 5f, box.width - 20f, 24f), search, SearchStyle());

            listHover = null;
            float y = box.yMax + 14f;
            float bottom = panel.yMax - 16f;
            for (int c = 0; c < 5; c++)
            {
                var kind = (Category)c;
                List<Place> rows = places.FindAll(p => p.Kind == kind && (search.Length == 0 || Matches(p)));
                if (rows.Count == 0) continue;
                HudKit.Label(new Rect(panel.x + 18f, y, 300f, 16f), LayerNames[c].ToUpperInvariant() + CategorySummary(kind),
                    HudKit.Text(12, true, true), LayerColors[c] == HudKit.Cream ? HudKit.Orange : LayerColors[c]);
                y += 22f;
                if (kind == Category.Trash)
                {
                    // Los contenedores van juntos en un renglón (el más cercano lleno).
                    Place nearest = NearestFull(rows);
                    y = ListRow(panel, y, nearest ?? rows[0], $"{rows.FindAll(p => p.Bin.HasLoot).Count} de {rows.Count} llenos · clic: el más cercano lleno", bottom);
                    continue;
                }
                foreach (Place place in rows) y = ListRow(panel, y, place, place.Status(), bottom);
                y += 6f;
            }
            if (Route.Active)
            {
                var gps = new Rect(panel.x + 16f, panel.yMax - 74f, panel.width - 32f, 58f);
                HudKit.Panel(gps, new Color32(70, 46, 112, 255), 10);
                HudKit.Label(new Rect(gps.x + 12f, gps.y + 8f, 300f, 20f), "GPS · " + RouteName, HudKit.Text(15, true), HudKit.Cream);
                HudKit.Label(new Rect(gps.x + 12f, gps.y + 31f, 300f, 18f), $"{Mathf.RoundToInt(Route.Length)} m por la calle · Supr borra la ruta", HudKit.Text(12, false, true), HudKit.CreamDim);
            }
        }

        private string CategorySummary(Category kind)
        {
            return "";
        }

        private Place NearestFull(List<Place> bins)
        {
            Place best = null;
            float distance = float.PositiveInfinity;
            Vector3 me = player.transform.position;
            foreach (Place place in bins)
            {
                if (!place.Bin.HasLoot) continue;
                float d = (place.Position() - me).sqrMagnitude;
                if (d < distance)
                {
                    distance = d;
                    best = place;
                }
            }
            return best;
        }

        private float ListRow(Rect panel, float y, Place place, string status, float bottom)
        {
            if (y + 44f > bottom - (Route.Active ? 70f : 0f)) return y;
            var row = new Rect(panel.x + 10f, y, panel.width - 20f, 42f);
            bool hot = row.Contains(Mouse) || place == selected;
            if (row.Contains(Mouse)) listHover = place;
            if (hot) HudKit.Panel(row, new Color32(255, 255, 255, 22), 8);
            Color color = LayerColors[(int)place.Kind];
            HudKit.Panel(new Rect(row.x + 8f, row.y + 11f, 20f, 20f), color, 10);
            if (place.Letter != null) HudKit.Label(new Rect(row.x + 8f, row.y + 11f, 20f, 20f), place.Letter, HudKit.Text(11, true, true, TextAnchor.MiddleCenter), Color.white);
            HudKit.Label(new Rect(row.x + 38f, row.y + 4f, 220f, 20f), place.Kind == Category.Trash ? "Contenedores de basura" : place.Name, HudKit.Text(15, true), HudKit.Cream);
            HudKit.Label(new Rect(row.x + 38f, row.y + 23f, 260f, 16f), status, HudKit.Text(12, false, true), HudKit.CreamDim);
            float meters = Vector3.Distance(place.Position(), player.transform.position);
            HudKit.Label(new Rect(row.xMax - 70f, row.y + 6f, 62f, 16f), $"{Mathf.RoundToInt(meters)} m", HudKit.Text(12, true, true, TextAnchor.UpperRight), HudKit.CreamDim);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && row.Contains(e.mousePosition))
            {
                Select(place, true);
                e.Use();
            }
            return y + 46f;
        }

        private void DrawTop()
        {
            float x = mapArea.x;
            float y = 24f;
            HudKit.Label(new Rect(x, y + 4f, 60f, 20f), "CAPAS", HudKit.Text(12, true, true), HudKit.CreamDim);
            x += 58f;
            for (int i = 0; i < layers.Length; i++)
            {
                GUIStyle style = HudKit.Text(13, true, true, TextAnchor.MiddleCenter);
                float w = HudKit.Width(LayerNames[i], style) + 34f;
                var chip = new Rect(x, y, w, 28f);
                HudKit.Panel(chip, layers[i] ? new Color32(255, 255, 255, 34) : new Color32(255, 255, 255, 10), 14);
                HudKit.Panel(new Rect(chip.x + 9f, chip.y + 9f, 10f, 10f), layers[i] ? LayerColors[i] : new Color32(90, 88, 96, 255), 5);
                HudKit.Label(new Rect(chip.x + 22f, chip.y, w - 26f, 28f), LayerNames[i], style, layers[i] ? HudKit.Cream : HudKit.CreamDim);
                Event e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0 && chip.Contains(e.mousePosition))
                {
                    ToggleLayer(i);
                    e.Use();
                }
                x += w + 8f;
            }
            HudKit.Label(new Rect(mapArea.x, mapArea.yMax + 12f, mapArea.width, 18f),
                "Rueda: zoom · arrastrar: mover · clic: ficha · clic derecho: marcar destino (GPS) · Supr: borrar ruta",
                HudKit.Text(13, false, true, TextAnchor.UpperCenter), HudKit.CreamDim);
        }

        public void ToggleLayer(int i)
        {
            layers[i] = !layers[i];
            PlayerPrefs.SetInt("mapa.capa." + i, layers[i] ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void DrawZoomButtons()
        {
            string[] labels = { "+", "–", "" };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(mapArea.xMax - 52f, mapArea.yMax - 150f + i * 46f, 40f, 40f);
                bool hot = r.Contains(Mouse);
                HudKit.Panel(r, hot ? new Color32(60, 56, 70, 245) : new Color32(30, 28, 36, 235), 10);
                if (i < 2) HudKit.Label(r, labels[i], HudKit.Text(22, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
                else
                {
                    HudKit.Panel(new Rect(r.center.x - 9f, r.center.y - 9f, 18f, 18f), HudKit.Cream, 9);
                    HudKit.Panel(new Rect(r.center.x - 6f, r.center.y - 6f, 12f, 12f), new Color32(30, 28, 36, 255), 6);
                    HudKit.Panel(new Rect(r.center.x - 3f, r.center.y - 3f, 6f, 6f), HudKit.Cream, 3);
                }
                Event e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
                {
                    if (i == 0) ZoomAt(mapArea.center, 1.4f);
                    else if (i == 1) ZoomAt(mapArea.center, 1f / 1.4f);
                    else
                    {
                        Vector3 me = player.transform.position;
                        center = new Vector2(me.x, me.z);
                        velocity = Vector2.zero;
                    }
                    e.Use();
                }
            }
        }

        private void DrawCard(Place place)
        {
            float w = 340f;
            float lootHeight = place.Loot.Count > 0 ? 30f + Mathf.Ceil(place.Loot.Count / 2f) * 22f : 0f;
            GUIStyle body = HudKit.Text(14, false, false, TextAnchor.UpperLeft, true);
            float textHeight = HudKit.Height(place.Description, body, w - 36f);
            float h = 150f + textHeight + lootHeight + 50f;
            var card = new Rect(mapArea.xMax - w - 16f, mapArea.y + 16f, w, h);
            HudKit.Panel(card, new Color32(30, 28, 36, 245), 12);
            Color color = LayerColors[(int)place.Kind];
            HudKit.Panel(new Rect(card.x, card.y, card.width, 6f), color, 3);
            float x = card.x + 18f, y = card.y + 18f;
            HudKit.Label(new Rect(x, y, w - 60f, 16f), LayerNames[(int)place.Kind].ToUpperInvariant(), HudKit.Text(12, true, true), color == HudKit.Cream ? HudKit.Orange : color);
            var closeRect = new Rect(card.xMax - 38f, card.y + 12f, 26f, 26f);
            HudKit.Label(closeRect, "×", HudKit.Text(22, true, false, TextAnchor.MiddleCenter), closeRect.Contains(Mouse) ? HudKit.Cream : HudKit.CreamDim);
            y += 20f;
            HudKit.Label(new Rect(x, y, w - 36f, 28f), place.Name, HudKit.Text(22, true), HudKit.Cream);
            y += 34f;
            HudKit.Label(new Rect(x, y, w - 36f, textHeight + 4f), place.Description, body, HudKit.CreamDim);
            y += textHeight + 12f;
            if (place.Loot.Count > 0)
            {
                HudKit.Label(new Rect(x, y, 200f, 16f), "PUEDE SALIR", HudKit.Text(12, true, true), HudKit.CreamDim);
                y += 22f;
                for (int i = 0; i < place.Loot.Count; i++)
                {
                    (string name, ItemRarity rarity) = place.Loot[i];
                    float cx = x + (i % 2) * ((w - 36f) / 2f);
                    float cy = y + (i / 2) * 22f;
                    HudKit.Panel(new Rect(cx, cy + 5f, 8f, 8f), ItemColors.Edge(rarity), 4);
                    HudKit.Label(new Rect(cx + 14f, cy, (w - 36f) / 2f - 14f, 18f), name, HudKit.Text(13, true, true), ItemColors.Edge(rarity));
                }
                y += Mathf.Ceil(place.Loot.Count / 2f) * 22f + 8f;
            }
            HudKit.Label(new Rect(x, y, w - 36f, 18f), "Estado: " + place.Status(), HudKit.Text(14, true, true), HudKit.Cream);
            y += 22f;
            float meters = Vector3.Distance(place.Position(), player.transform.position);
            HudKit.Label(new Rect(x, y, w - 36f, 18f), $"A {Mathf.RoundToInt(meters)} m en línea recta · Sin dueño", HudKit.Text(13, false, true), HudKit.CreamDim);
            y += 30f;
            var go = new Rect(x, y, w - 36f, 40f);
            bool hot = go.Contains(Mouse);
            HudKit.Panel(go, hot ? new Color32(255, 186, 110, 255) : HudKit.Orange, 8);
            HudKit.Label(go, "Llevame (GPS)", HudKit.Text(17, true, false, TextAnchor.MiddleCenter), HudKit.Dark);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                if (go.Contains(e.mousePosition))
                {
                    SetDestination(place.Position(), place.Kind == Category.Trash ? "Contenedor de basura" : place.Name);
                    e.Use();
                }
                else if (closeRect.Contains(e.mousePosition))
                {
                    selected = null;
                    e.Use();
                }
                else if (card.Contains(e.mousePosition)) e.Use();
            }
        }

        public void Select(Place place, bool centerOnIt)
        {
            if (place != null && place.Kind == Category.Trash && place.Bin != null && !place.Bin.HasLoot)
            {
                // Desde la lista: el contenedor lleno más cercano
                Place full = NearestFull(places.FindAll(p => p.Kind == Category.Trash));
                if (full != null) place = full;
            }
            selected = place;
            if (place != null && centerOnIt)
            {
                Vector3 p = place.Position();
                center = new Vector2(p.x, p.z);
                velocity = Vector2.zero;
            }
        }

        public Place FindPlace(string name) => places.Find(p => p.Name == name);

        private void ZoomAt(Vector2 screen, float factor)
        {
            Vector3 before = ToWorld(screen);
            zoom = Mathf.Clamp(zoom * factor, 0.55f, 7f);
            Vector3 after = ToWorld(screen);
            center += new Vector2(before.x - after.x, before.z - after.z);
        }

        /// <summary>Demo grabada: acerca o aleja hacia un punto de la pantalla.</summary>
        public void DemoZoom(Vector2 screen, float factor) => ZoomAt(screen, factor);

        /// <summary>Demo grabada: centra la vista en un punto del mundo.</summary>
        public void DemoCenter(Vector3 world, float newZoom)
        {
            center = new Vector2(world.x, world.z);
            zoom = newZoom;
        }

        /// <summary>Demo grabada: clic derecho en un punto del mundo (marca el destino).</summary>
        public void DemoMark(Vector3 world) => SetDestination(world, "Punto marcado");

        public Vector2 DemoScreenOf(Vector3 world) => ToScreen(world);

        private void HandleInput(Event e)
        {
            if (DemoMouse != null) return;
            bool inMap = mapArea.Contains(e.mousePosition);
            switch (e.type)
            {
                case EventType.ScrollWheel when inMap:
                    ZoomAt(e.mousePosition, e.delta.y < 0f ? 1.18f : 1f / 1.18f);
                    e.Use();
                    break;
                case EventType.MouseDown when inMap && e.button == 0 && e.clickCount == 2 && TestTools.Instance != null && TestTools.Instance.On:
                    dragging = false;
                    Close();
                    TestTools.Instance.TeleportNear(ToWorld(e.mousePosition));
                    e.Use();
                    break;
                case EventType.MouseDown when inMap && e.button == 0:
                    dragging = true;
                    dragMoved = false;
                    dragStart = e.mousePosition;
                    velocity = Vector2.zero;
                    GUI.FocusControl(null);
                    e.Use();
                    break;
                case EventType.MouseDrag when dragging:
                    center -= new Vector2(e.delta.x, -e.delta.y) / zoom;
                    velocity = Vector2.Lerp(velocity, e.delta / Mathf.Max(Time.unscaledDeltaTime, 0.008f), 0.5f);
                    if ((e.mousePosition - dragStart).sqrMagnitude > 16f) dragMoved = true;
                    e.Use();
                    break;
                case EventType.MouseUp when dragging && e.button == 0:
                    dragging = false;
                    if (!dragMoved)
                    {
                        velocity = Vector2.zero;
                        Select(hovered != null && hovered != listHover ? hovered : null, false);
                    }
                    e.Use();
                    break;
                case EventType.MouseDown when inMap && e.button == 1:
                {
                    Vector3 world = ToWorld(e.mousePosition);
                    if (hovered != null && hovered != listHover) SetDestination(hovered.Position(), hovered.Name);
                    else SetDestination(world, "Punto marcado");
                    e.Use();
                    break;
                }
            }
        }

        private void DrawCursor(Vector2 at)
        {
            Texture2D white = HudKit.Solid(Color.white);
            Texture2D black = HudKit.Solid(Color.black);
            for (int row = 0; row < 18; row++)
            {
                float width = Mathf.Max(1f, row * 0.62f);
                GUI.DrawTexture(new Rect(at.x - 1, at.y + row - 1, width + 2, 2), black);
                GUI.DrawTexture(new Rect(at.x, at.y + row, width, 1), white);
            }
        }

        private GUIStyle searchStyle;

        private GUIStyle SearchStyle()
        {
            if (searchStyle != null) return searchStyle;
            searchStyle = new GUIStyle(HudKit.Text(15, false, false)) { clipping = TextClipping.Clip };
            searchStyle.normal.textColor = searchStyle.focused.textColor = searchStyle.hover.textColor = new Color32(244, 241, 234, 255);
            searchStyle.normal.background = searchStyle.focused.background = searchStyle.hover.background = null;
            return searchStyle;
        }

        private static Texture2D arrow;

        /// <summary>El jugador en el mapa: triángulo naranja con borde blanco (punta arriba = norte).</summary>
        private static Texture2D MakeTriangle()
        {
            const int w = 48, h = 56;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // punta arriba (en la textura, y alto = arriba)
                    float t = y / (float)(h - 1);
                    float halfWidth = (1f - t) * (w / 2f - 2f);
                    float dx = Mathf.Abs(x + 0.5f - w / 2f);
                    bool inside = dx <= halfWidth && y > 2;
                    bool inner = dx <= halfWidth - 5f && y > 8 && t < 0.86f;
                    texture.SetPixel(x, y, inner ? (Color)HudKit.Orange : inside ? Color.white : Color.clear);
                }
            }
            texture.Apply();
            return texture;
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        private static Vector3 ToUnity(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
