using Litoral.Client.Characters;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Interface;
using Litoral.Client.Options;
using Litoral.Client.Trash;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEngine;

namespace Litoral.Client.Inventory
{
    /// <summary>
    /// Ventanas de inventario en grilla (GDD §17): la mochila sola (Tab), un mueble abierto junto a la mochila,
    /// la mochila junto a lo que se le ofrece al reducidor y un contenedor de basura junto a la mochila.
    /// Como en el género: arrastrar mueve, doble clic pasa al otro lado (o un clic, si está la opción), clic derecho
    /// abre un menú (Abrir un paquete, Pasar), mantener G y pasar el mouse por encima pasa todo lo que toca,
    /// R gira lo que se arrastra. Las reglas (qué entra, qué se puede mover) son de la simulación.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class InventoryUi : MonoBehaviour
    {
        public const KeyCode BackpackKey = KeyCode.Tab;
        public const KeyCode RotateKey = KeyCode.R;
        private const float Cell = 58f;
        private const float DemoPressSeconds = 0.7f;

        public enum Mode
        {
            None,
            Backpack,
            Container,
            Fence,
            Trash,
        }

        [SerializeField] private ShopHeistController heist;
        [SerializeField] private FenceController fence;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private TrashController trash;

        private struct Panel
        {
            public GridInventory Grid;
            public Rect Area;
        }

        private sealed class DemoAnimation
        {
            public GridInventory From;
            public GridItem Item;
            public GridInventory To;
            public int X;
            public int Y;
            public bool Rotated;
            public float Start;
            public float Seconds;
        }

        private readonly Panel[] panels = new Panel[2];
        private int panelCount;

        private GridInventory dragFrom;
        private GridItem dragItem;
        private bool dragRotated;
        private Vector2Int grab;

        private DemoAnimation animation;
        private string pressedButton;
        private float pressedAt;
        private bool demoBackpack;

        // Menú del clic derecho
        private GridItem menuItem;
        private GridInventory menuGrid;
        private Vector2 menuAt;
        private GridItem lastSwept;

        private GUIStyle panelStyle;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle small;
        private GUIStyle hint;
        private GUIStyle itemName;
        private GUIStyle itemValue;
        private GUIStyle itemCount;
        private GUIStyle coverMark;
        private GUIStyle button;
        private GUIStyle buttonHot;
        private Texture2D white;
        private Texture2D dim;
        private Texture2D cellTexture;

        [Tooltip("Segundos que espera la ventana de una vitrina recién rota, para ver el vidrio estallar.")]
        [SerializeField] private float smashRevealSeconds = 0.6f;
        private int revealFixture = -1;
        private float revealSince;
        private bool[] revealedSmash = new bool[0];

        public Mode Current { get; private set; }
        public bool Hidden { get; set; }

        private void Update()
        {
            HeistState heistState = heist.State;
            ForgetRepairedGlass(heistState);
            bool container = heistState != null && heistState.BrowsingFixture >= 0 && ContainerRevealed(heistState);
            bool trading = fence != null && fence.State != null && fence.State.Trading;
            bool searching = trash != null && trash.State != null && trash.State.Open >= 0;
            if (container) Current = Mode.Container;
            else if (trading) Current = Mode.Fence;
            else if (searching) Current = Mode.Trash;
            else if (Current == Mode.Container || Current == Mode.Fence || Current == Mode.Trash || (Current == Mode.Backpack && keyboard.Frozen))
            {
                Current = demoBackpack ? Mode.Backpack : Mode.None;
            }

            if (Input.GetKeyDown(BackpackKey) || (Current != Mode.None && Input.GetKeyDown(KeyCode.Escape)))
            {
                if (Current == Mode.None)
                {
                    if (keyboard.Active && !keyboard.Frozen) Current = Mode.Backpack;
                }
                else
                {
                    Close();
                }
            }
            if (dragItem != null && Input.GetKeyDown(RotateKey))
            {
                dragRotated = !dragRotated;
                grab = new Vector2Int(grab.y, grab.x);
            }
            if (Current == Mode.None) CancelDrag();
            ModalUi.Open = Current != Mode.None;
            UpdateDemo();
        }

        /// <summary>
        /// Si la vitrina se abrió rompiendo el vidrio, la ventana espera un momento para que se vea estallar.
        /// </summary>
        private bool ContainerRevealed(HeistState state)
        {
            int fixture = state.BrowsingFixture;
            if (!state.Fixtures[fixture].Smashed) return true;
            if (fixture == revealFixture) return Time.time - revealSince >= smashRevealSeconds;
            if (fixture < revealedSmash.Length && revealedSmash[fixture]) return true;
            revealFixture = fixture;
            revealSince = Time.time;
            if (revealedSmash.Length < state.Fixtures.Length) revealedSmash = new bool[state.Fixtures.Length];
            revealedSmash[fixture] = true;
            return false;
        }

        /// <summary>Olvida las vitrinas ya mostradas cuando el golpe se reinicia (vidrios sanos de nuevo).</summary>
        private void ForgetRepairedGlass(HeistState state)
        {
            if (state == null) return;
            for (int i = 0; i < revealedSmash.Length && i < state.Fixtures.Length; i++)
            {
                if (revealedSmash[i] && !state.Fixtures[i].Smashed) revealedSmash[i] = false;
            }
            if (state.BrowsingFixture < 0) revealFixture = -1;
        }

        private void OnDisable() => ModalUi.Open = false;

        /// <summary>Cierra la ventana (y avisa a la simulación: el mueble deja de estar abierto, lo ofrecido vuelve).</summary>
        public void Close()
        {
            switch (Current)
            {
                case Mode.Container:
                    // F2 parte C: en red lo cierra el servidor (acá se cierra ya, para que la ventana no vuelva a abrirse).
                    if (Net != null) Net.Request(new Litoral.Net.HeistRequest { Kind = Litoral.Net.HeistRequestKind.CloseContainer });
                    if (Net != null) heist.NetClosed();
                    HeistSystem.CloseContainer(heist.State);
                    break;
                case Mode.Fence:
                    fence.CloseTrade();
                    break;
                case Mode.Trash:
                    trash.Close();
                    break;
            }
            demoBackpack = false;
            menuItem = null;
            Current = Mode.None;
            CancelDrag();
        }

        private void CancelDrag()
        {
            dragFrom = null;
            dragItem = null;
        }

        // ------------------------------------------------------------------ reglas

        /// <summary>F2 parte C: en una partida en red, la mochila y los muebles los mueve el servidor.</summary>
        private static Litoral.Client.Red.NetClientHost Net => Litoral.Client.Red.NetClientHost.Instance;

        /// <summary>En red: pide el movimiento al servidor (el objeto se nombra por su celda). Devuelve si se pudo pedir.</summary>
        private bool NetMove(GridInventory from, GridItem item, GridInventory to, int x, int y, bool rotated, bool quick)
        {
            Litoral.Net.HeistGrid? Which(GridInventory grid) =>
                grid == heist.Bag.Grid ? Litoral.Net.HeistGrid.Bag : grid != null && grid == ContainerGrid ? Litoral.Net.HeistGrid.Container : (Litoral.Net.HeistGrid?)null;
            Litoral.Net.HeistGrid? a = Which(from), b = Which(to);
            if (a == null || b == null || item == null) return false;
            Net.Request(new Litoral.Net.HeistRequest
            {
                Kind = quick ? Litoral.Net.HeistRequestKind.QuickMove : Litoral.Net.HeistRequestKind.Move,
                From = a.Value, ItemX = (byte)item.X, ItemY = (byte)item.Y,
                To = b.Value, X = (byte)Mathf.Max(0, x), Y = (byte)Mathf.Max(0, y), Rotated = rotated,
            });
            return true;
        }

        private bool Move(GridInventory from, GridItem item, GridInventory to, int x, int y, bool rotated)
        {
            if (Net != null)
            {
                bool allowed = Current == Mode.Container || (from == to && from == heist.Bag.Grid);
                return allowed && NetMove(from, item, to, x, y, rotated, false);
            }
            switch (Current)
            {
                case Mode.Container: return HeistSystem.RequestMove(heist.State, from, item, to, x, y, rotated, false);
                case Mode.Fence: return fence.State.Trading && Offerable(item, to) && GridInventory.TryMove(from, item, to, x, y, rotated);
                case Mode.Trash: return TrashSystem.CanTake(trash.State, item) && GridInventory.TryMove(from, item, to, x, y, rotated);
                default: return from == to && GridInventory.TryMove(from, item, to, x, y, rotated);
            }
        }

        private bool QuickMove(GridInventory from, GridItem item)
        {
            if (panelCount < 2) return false;
            GridInventory to = panels[0].Grid == from ? panels[1].Grid : panels[0].Grid;
            if (Net != null) return Current == Mode.Container && NetMove(from, item, to, 0, 0, false, true);
            switch (Current)
            {
                case Mode.Container:
                    return HeistSystem.RequestMove(heist.State, from, item, to, 0, 0, false, true);
                case Mode.Fence:
                    return fence.State.Trading && Offerable(item, to) && GridInventory.TryQuickMove(from, item, to);
                case Mode.Trash:
                    return TrashSystem.CanTake(trash.State, item) && GridInventory.TryQuickMove(from, item, to);
                default:
                    return false;
            }
        }

        /// <summary>La plata no se le ofrece al reducidor (no la compra: ya es plata).</summary>
        private bool Offerable(GridItem item, GridInventory to) => to != fence.State.Offer || FenceSystem.CanOffer(item.Item);

        private GridInventory ContainerGrid
        {
            get
            {
                HeistState state = heist.State;
                return state != null && state.BrowsingFixture >= 0 ? state.Fixtures[state.BrowsingFixture].Contents : null;
            }
        }

        private GridInventory TrashGrid => trash != null && trash.State != null && trash.State.OpenBin != null ? trash.State.OpenBin.Grid : null;

        private void Press(string name)
        {
            switch (name)
            {
                case "Tomar todo":
                    if (Current == Mode.Container && ContainerGrid != null)
                    {
                        // MB.3: de a uno, 0,75 s cada objeto.
                        foreach (GridItem item in new System.Collections.Generic.List<GridItem>(ContainerGrid.Items))
                        {
                            if (Net != null)
                            {
                                if (!heist.State.Fixtures[heist.State.BrowsingFixture].IsHidden(item) && !heist.State.Taking.Exists(p => p.Item == item))
                                    NetMove(ContainerGrid, item, heist.Bag.Grid, 0, 0, false, true);
                            }
                            else HeistSystem.RequestMove(heist.State, ContainerGrid, item, heist.Bag.Grid, 0, 0, false, true);
                        }
                    }
                    if (Current == Mode.Trash && TrashGrid != null)
                    {
                        foreach (GridItem item in new System.Collections.Generic.List<GridItem>(TrashGrid.Items))
                        {
                            QuickMove(TrashGrid, item);
                        }
                    }
                    break;
                case "Vender":
                    if (Current == Mode.Fence) fence.Sell();
                    break;
                case "Cerrar":
                    Close();
                    break;
            }
        }

        // ------------------------------------------------------------------ demo grabada

        /// <summary>Demo: mueve un objeto mostrando el arrastre (vuela de su celda a la nueva).</summary>
        public void DemoMove(GridInventory from, GridItem item, GridInventory to, int x, int y, bool rotated, float seconds)
        {
            // Del mueble a la mochila no vuela: entra en la fila y se ve la barra sobre el objeto (MB.3).
            if (Current == Mode.Container && from == ContainerGrid && to != from)
            {
                demoTake = Move(from, item, to, x, y, rotated) ? item : null;
                return;
            }
            animation = new DemoAnimation
            {
                From = from, Item = item, To = to, X = x, Y = y, Rotated = rotated, Start = Time.time, Seconds = seconds,
            };
        }

        /// <summary>Demo: "aprieta" un botón de la ventana (se ve resaltado un momento y después actúa).</summary>
        public void DemoPress(string name)
        {
            pressedButton = name;
            pressedAt = Time.time;
        }

        /// <summary>Demo: abre o cierra la mochila sola.</summary>
        public void DemoBackpack(bool open)
        {
            demoBackpack = open;
            if (open && Current == Mode.None) Current = Mode.Backpack;
            if (!open && Current == Mode.Backpack) Current = Mode.None;
        }

        /// <summary>
        /// La demo espera: un arrastre o un botón en curso, algo pasando del mueble a la mochila, o todavía hay cosas
        /// tapadas en la grilla que se está revisando (mueble o basura).
        /// </summary>
        public bool DemoBusy => animation != null || pressedButton != null
            || (heist != null && heist.State != null && heist.State.Taking.Count > 0)
            || (Net != null && Net.WaitingForServer)
            || StillSearching();

        private bool StillSearching()
        {
            HeistState state = heist != null ? heist.State : null;
            if (state != null && state.BrowsingFixture >= 0)
            {
                // Abierto pero todavía sin ventana (vidrio recién roto) o con cosas tapadas.
                if (Current != Mode.Container || state.Fixtures[state.BrowsingFixture].Hidden.Count > 0) return true;
            }
            return trash != null && trash.State != null && trash.State.OpenBin != null && trash.State.OpenBin.Hidden.Count > 0;
        }

        private GridItem demoTake;

        private void UpdateDemo()
        {
            if (animation != null && Time.time - animation.Start >= animation.Seconds)
            {
                DemoAnimation a = animation;
                animation = null;
                if (!Move(a.From, a.Item, a.To, a.X, a.Y, a.Rotated))
                {
                    Debug.LogWarning($"[Litoral] Demo: no se pudo mover {a.Item.Item.Name} a ({a.X}, {a.Y})");
                }
            }
            if (pressedButton != null && Time.time - pressedAt >= DemoPressSeconds)
            {
                string name = pressedButton;
                pressedButton = null;
                Press(name);
            }
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (Hidden || Current == Mode.None) return;
            EnsureStyles();
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), dim);
            panelCount = 0;
            Backpack bag = heist.Bag;
            string cash = "Efectivo: " + ShopHeistController.Money(bag.Cash) + " (plata sucia, hasta $ 25.000 por casilla)";

            switch (Current)
            {
                case Mode.Backpack:
                {
                    Rect area = Layout(bag.Grid, null, out _);
                    DrawPanel("MOCHILA", Capacity(bag.Grid), bag.Grid, area, cash);
                    break;
                }
                case Mode.Container:
                {
                    GridInventory shelf = ContainerGrid;
                    if (shelf == null) return;
                    Rect left = Layout(shelf, bag.Grid, out Rect right);
                    string name = HeistHud.SpotName(heist.Layout.Fixtures[heist.State.BrowsingFixture].Kind).ToUpperInvariant();
                    var shelfHidden = CoverOf(shelf, out _);
                    DrawPanel(name, SearchingOr(shelfHidden, shelf.IsEmpty ? "Vacío" : $"Vale {ShopHeistController.Money(RevealedValue(shelf, shelfHidden))}"),
                        shelf, left, null);
                    DrawPanel("MOCHILA", Capacity(bag.Grid), bag.Grid, right, cash);
                    float by = left.yMax + 22f;
                    DrawButton("Tomar todo", new Rect(left.x, by, 150, 34), AnyRevealed(shelf, shelfHidden));
                    break;
                }
                case Mode.Trash:
                {
                    GridInventory bin = TrashGrid;
                    if (bin == null) return;
                    TrashBin open = trash.State.OpenBin;
                    Rect left = Layout(bin, bag.Grid, out Rect right);
                    string sub = open.Hidden.Count > 0 ? SearchingOr(open.Hidden, null)
                        : bin.IsEmpty ? "Vacío · se llena en " + TrashController.Clock(trash.SecondsToRefill(open))
                        : $"Vale {ShopHeistController.Money(bin.TotalValue)}";
                    DrawPanel("CONTENEDOR DE BASURA", sub, bin, left, "Sin alarma: cualquiera lo revisa");
                    DrawPanel("MOCHILA", Capacity(bag.Grid), bag.Grid, right, cash);
                    float by = left.yMax + 52f;
                    DrawButton("Tomar todo", new Rect(left.x, by, 150, 34), AnyRevealed(bin, open.Hidden));
                    break;
                }
                case Mode.Fence:
                {
                    FenceState state = fence.State;
                    Rect left = Layout(bag.Grid, state.Offer, out Rect right);
                    DrawPanel("MOCHILA", Capacity(bag.Grid), bag.Grid, left, cash);
                    int pays = FenceSystem.OfferValue(state, fence.Tuning);
                    DrawPanel("AL REDUCIDOR", state.Offer.IsEmpty ? "Arrastrá lo que querés vender" : $"Te paga {ShopHeistController.Money(pays)}",
                        state.Offer, right, FenceTerms(fence.Tuning.PriceRate, state.PriceFactor) + " Paga sobre la mesa.");
                    float by = Mathf.Max(left.yMax, right.yMax) + 50f;
                    DrawButton("Vender", new Rect(right.x, by, 150, 34), !state.Offer.IsEmpty);
                    break;
                }
            }
            float bottom = 0f;
            for (int i = 0; i < panelCount; i++) bottom = Mathf.Max(bottom, panels[i].Area.yMax);
            DrawButton("Cerrar", new Rect(Screen.width / 2f - 75f, bottom + 100f, 150, 34), true);
            string pass = GameOptions.QuickTransfer ? "un clic pasa al otro lado" : "doble clic pasa al otro lado";
            GUI.Label(new Rect(0, bottom + 144f, Screen.width, 24),
                Current == Mode.Backpack
                    ? "Arrastrá para acomodar · clic derecho: abrir un paquete · R gira lo que arrastrás · Tab cierra"
                    : $"Arrastrá para mover · {pass} · mantené G y pasá el mouse para pasar todo · clic derecho: más · Tab cierra", hint);

            HandleMenu(Event.current);
            HandleMouse(Event.current);
            HandleSweep(Event.current);
            DrawDragged();
            DrawAnimation();
            DrawTooltip();
            DrawMenu();
        }

        private static string Capacity(GridInventory grid) =>
            $"{grid.UsedCells} de {grid.Width * grid.Height} lugares · vale {ShopHeistController.Money(grid.TotalValue)}";

        /// <summary>Una o dos grillas centradas en la pantalla.</summary>
        private static Rect Layout(GridInventory first, GridInventory second, out Rect secondArea)
        {
            const float gap = 110f;
            float w1 = first.Width * Cell, h1 = first.Height * Cell;
            float w2 = second != null ? second.Width * Cell : 0f, h2 = second != null ? second.Height * Cell : 0f;
            float total = w1 + (second != null ? gap + w2 : 0f);
            float x = Screen.width / 2f - total / 2f;
            float top = Screen.height / 2f - Mathf.Max(h1, h2) / 2f - 40f;
            secondArea = new Rect(x + w1 + gap, top, w2, h2);
            return new Rect(x, top, w1, h1);
        }

        private void DrawPanel(string name, string subtitle, GridInventory grid, Rect area, string footer)
        {
            float extra = footer != null ? 30f : 0f;
            GUI.Box(new Rect(area.x - 18, area.y - 70, area.width + 36, area.height + 88 + extra), GUIContent.none, panelStyle);
            GUI.Label(new Rect(area.x, area.y - 62, area.width + 200, 28), name, title);
            GUI.Label(new Rect(area.x, area.y - 34, area.width + 200, 24), subtitle, small);
            if (footer != null) GUI.Label(new Rect(area.x, area.yMax + 10, area.width + 300, 24), footer, small);

            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GUI.DrawTexture(new Rect(area.x + x * Cell + 1, area.y + y * Cell + 1, Cell - 2, Cell - 2), cellTexture);
                }
            }
            DrawDropPreview(grid, area);
            var hidden = CoverOf(grid, out float revealProgress);
            foreach (GridItem item in grid.Items)
            {
                if (item == dragItem || (animation != null && item == animation.Item)) continue;
                if (hidden != null && hidden.Contains(item)) continue;
                Rect itemRect = ItemRect(area, item.X, item.Y, item.Width, item.Height);
                DrawItem(itemRect, item);
                if (Current == Mode.Container && grid == ContainerGrid) DrawTaking(itemRect, item);
            }
            if (hidden != null && hidden.Count > 0) DrawCover(grid, area, hidden, revealProgress);
            if (panelCount < panels.Length) panels[panelCount++] = new Panel { Grid = grid, Area = area };
        }

        /// <summary>Objeto en la fila para pasar a la mochila: se oscurece y el que se está pasando muestra su barra.</summary>
        private void DrawTaking(Rect rect, GridItem item)
        {
            float progress = HeistSystem.TakeProgress(heist.State, item, heist.Tuning);
            if (progress < 0f) return;
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f * previous.a);
            GUI.DrawTexture(rect, white);
            var bar = new Rect(rect.x + 4, rect.yMax - 9, rect.width - 8, 5);
            GUI.color = new Color(0f, 0f, 0f, 0.7f * previous.a);
            GUI.DrawTexture(bar, white);
            GUI.color = new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, previous.a);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * progress, bar.height), white);
            GUI.color = previous;
        }

        private static Rect ItemRect(Rect area, int x, int y, int width, int height) =>
            new Rect(area.x + x * Cell + 3, area.y + y * Cell + 3, width * Cell - 6, height * Cell - 6);

        private void DrawItem(Rect rect, GridItem placed)
        {
            LootItem item = placed.Item;
            Color previous = GUI.color;
            Color tint = ItemColors.For(item.Rarity);
            GUI.color = new Color(previous.r * tint.r, previous.g * tint.g, previous.b * tint.b, previous.a);
            GUI.DrawTexture(rect, white);
            // Borde de color de la rareza (más vivo) y brillo arriba
            Color edge = ItemColors.Edge(item.Rarity);
            GUI.color = new Color(edge.r, edge.g, edge.b, previous.a);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - 3, rect.width, 3), white);
            GUI.color = new Color(1f, 1f, 1f, 0.25f * previous.a);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2), white);
            GUI.color = previous;
            // En una pila, la cantidad va en la segunda línea a la derecha (el nombre queda en una sola línea si no hay lugar).
            // La plata no lleva "×N": la pila es el monto, que ya se ve abajo.
            bool stacked = placed.Count > 1 && !item.IsCash;
            float nameHeight = stacked && rect.height < Cell * 1.5f ? 15f : rect.height - 20;
            GUI.Label(new Rect(rect.x + 3, rect.y + 2, rect.width - 4, rect.height - 18),
                FitName(ShortName(item), rect.width - 4, nameHeight), itemName);
            string value = item.Opens ? "Abrilo" : ShopHeistController.Money(placed.Value);
            GUI.Label(new Rect(rect.x + 4, rect.yMax - 20, rect.width - 8, 16), value, itemValue);
            if (stacked) GUI.Label(new Rect(rect.x + 4, rect.y + 17, rect.width - 6, 16), "×" + placed.Count, itemCount);
        }

        /// <summary>Nombre corto para la casilla: la plata como "Plata" y las fichas como "Ficha 25k" (el nombre entero está en el detalle).</summary>
        public static string ShortName(LootItem item)
        {
            if (item.IsCash) return "Plata";
            if (!item.IsChip) return item.Name;
            int value = item.Value;
            return "Ficha " + (value % 1000 == 0 ? value / 1000 + "k" : value.ToString());
        }

        /// <summary>
        /// Lo que todavía no se revisó, tapado: cada lugar se destapa de a uno (1,1 s); el próximo muestra una barra.
        /// </summary>
        private void DrawCover(GridInventory grid, Rect area, System.Collections.Generic.List<GridItem> hidden, float progress)
        {
            Color previous = GUI.color;
            for (int x = 0; x < grid.Width; x++)
            {
                for (int y = 0; y < grid.Height; y++)
                {
                    GridItem at = grid.ItemAt(x, y);
                    if (at != null && !hidden.Contains(at)) continue;
                    var cell = new Rect(area.x + x * Cell + 1, area.y + y * Cell + 1, Cell - 2, Cell - 2);
                    GUI.color = new Color(0.14f, 0.15f, 0.17f, 1f);
                    GUI.DrawTexture(cell, white);
                    GUI.color = previous;
                    GUI.Label(cell, "?", coverMark);
                }
            }
            GridItem next = hidden[0];
            if (progress >= 0f)
            {
                Rect r = ItemRect(area, next.X, next.Y, next.Width, next.Height);
                GUI.color = new Color(1f, 1f, 1f, 0.18f);
                GUI.DrawTexture(r, white);
                GUI.color = new Color(1f, 0.62f, 0.25f, 1f);
                GUI.DrawTexture(new Rect(r.x + 4, r.yMax - 8, (r.width - 8) * progress, 4), white);
                GUI.color = previous;
            }
        }

        private static readonly string[] Connectors = { "de", "del", "la", "el", "los", "las" };

        /// <summary>
        /// El nombre acomodado al lugar: una palabra por renglón si hace falta, sin "de"/"la" cuando no sobra lugar
        /// y las palabras que no entran, abreviadas con punto ("Auricul.").
        /// </summary>
        private string FitName(string name, float width, float height)
        {
            if (itemName.CalcSize(new GUIContent(name)).x <= width) return name;
            int maxLines = Mathf.Max(1, Mathf.FloorToInt(height / 15f));
            var words = new System.Collections.Generic.List<string>(name.Split(' '));
            if (words.Count > maxLines) words.RemoveAll(w => System.Array.IndexOf(Connectors, w.ToLowerInvariant()) >= 0);
            var lines = new System.Collections.Generic.List<string>();
            foreach (string word in words)
            {
                if (lines.Count > 0 && itemName.CalcSize(new GUIContent(lines[lines.Count - 1] + " " + word)).x <= width)
                {
                    lines[lines.Count - 1] += " " + word;
                    continue;
                }
                if (lines.Count == maxLines) break;
                string fitted = word;
                while (fitted.Length > 2 && itemName.CalcSize(new GUIContent(fitted == word ? fitted : fitted + ".")).x > width)
                {
                    fitted = fitted.Substring(0, fitted.Length - 1);
                }
                lines.Add(fitted == word ? word : fitted + ".");
            }
            return string.Join("\n", lines);
        }

        private void DrawDropPreview(GridInventory grid, Rect area)
        {
            if (dragItem == null) return;
            Vector2 mouse = Event.current.mousePosition;
            if (!area.Contains(mouse)) return;
            int width = dragRotated ? dragItem.Item.Height : dragItem.Item.Width;
            int height = dragRotated ? dragItem.Item.Width : dragItem.Item.Height;
            Vector2Int cell = CellAt(area, mouse) - grab;
            bool fits = grid.Fits(width, height, cell.x, cell.y, grid == dragFrom ? dragItem : null);
            Color previous = GUI.color;
            GUI.color = fits ? new Color(0.3f, 1f, 0.4f, 0.35f) : new Color(1f, 0.25f, 0.2f, 0.35f);
            GUI.DrawTexture(ItemRect(area, cell.x, cell.y, width, height), white);
            GUI.color = previous;
        }

        private void DrawButton(string name, Rect rect, bool enabled)
        {
            bool hot = pressedButton == name;
            GUI.enabled = enabled;
            if (GUI.Button(rect, name, hot ? buttonHot : button) && pressedButton == null) Press(name);
            GUI.enabled = true;
            if (hot) DrawCursor(rect.center + new Vector2(10f, 8f));
        }

        private void DrawDragged()
        {
            if (dragItem == null) return;
            Vector2 mouse = Event.current.mousePosition;
            int width = dragRotated ? dragItem.Item.Height : dragItem.Item.Width;
            int height = dragRotated ? dragItem.Item.Width : dragItem.Item.Height;
            var rect = new Rect(mouse.x - (grab.x + 0.5f) * Cell, mouse.y - (grab.y + 0.5f) * Cell, width * Cell - 6, height * Cell - 6);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            DrawItem(rect, dragItem);
            GUI.color = previous;
        }

        private void DrawAnimation()
        {
            if (animation == null) return;
            Rect? from = null, to = null;
            for (int i = 0; i < panelCount; i++)
            {
                if (panels[i].Grid == animation.From)
                {
                    from = ItemRect(panels[i].Area, animation.Item.X, animation.Item.Y, animation.Item.Width, animation.Item.Height);
                }
                if (panels[i].Grid == animation.To)
                {
                    int w = animation.Rotated ? animation.Item.Item.Height : animation.Item.Item.Width;
                    int h = animation.Rotated ? animation.Item.Item.Width : animation.Item.Item.Height;
                    to = ItemRect(panels[i].Area, animation.X, animation.Y, w, h);
                }
            }
            if (from == null || to == null) return;
            float t = Mathf.Clamp01((Time.time - animation.Start) / animation.Seconds);
            // Primero se "agarra" (un momento quieto), después viaja y se suelta.
            float travel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.9f, t));
            Rect a = from.Value, b = to.Value;
            var rect = new Rect(Vector2.Lerp(a.position, b.position, travel), Vector2.Lerp(a.size, b.size, travel));
            DrawItem(rect, animation.Item);
            DrawCursor(rect.position + new Vector2(Mathf.Min(rect.width, Cell) * 0.5f, Mathf.Min(rect.height, Cell) * 0.5f));
        }

        /// <summary>Flecha del mouse dibujada (en la demo grabada no hay mouse real).</summary>
        private void DrawCursor(Vector2 at)
        {
            Color previous = GUI.color;
            for (int row = 0; row < 18; row++)
            {
                float width = Mathf.Max(1f, row * 0.62f);
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(at.x - 1, at.y + row - 1, width + 2, 2), white);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(at.x, at.y + row, width, 1), white);
            }
            GUI.color = previous;
        }

        private void DrawTooltip()
        {
            if (dragItem != null || animation != null) return;
            Vector2 mouse = Event.current.mousePosition;
            for (int i = 0; i < panelCount; i++)
            {
                if (!panels[i].Area.Contains(mouse)) continue;
                Vector2Int cell = CellAt(panels[i].Area, mouse);
                GridItem item = panels[i].Grid.ItemAt(cell.x, cell.y);
                if (item == null || Covered(item) || menuItem != null) return;
                string line = item.Item.IsCash
                    ? $"Efectivo · {ShopHeistController.Money(item.Count)} (plata sucia; hasta {ShopHeistController.Money(item.Item.StackLimit)} por casilla)"
                    : $"{item.Item.Name} · {ItemColors.RarityName(item.Item.Rarity)} · " +
                    (item.Item.Opens ? "clic derecho → Abrir" : item.Count > 1 ? $"{item.Count} × {ShopHeistController.Money(item.Item.Value)}" : $"vale {ShopHeistController.Money(item.Item.Value)}");
                if (Current == Mode.Fence && !item.Item.IsCash) line += $" · el reducidor paga {ShopHeistController.Money(FenceSystem.PriceOf(item.Item, fence.Tuning, fence.State.PriceFactor) * item.Count)}";
                var rect = new Rect(mouse.x + 16, mouse.y + 12, 470, 30);
                GUI.Box(rect, GUIContent.none, panelStyle);
                GUI.Label(new Rect(rect.x + 10, rect.y + 4, rect.width - 20, 24), line, small);
                return;
            }
        }

        private static Vector2Int CellAt(Rect area, Vector2 point) =>
            new Vector2Int(Mathf.FloorToInt((point.x - area.x) / Cell), Mathf.FloorToInt((point.y - area.y) / Cell));

        private bool Covered(GridItem item)
        {
            if (Current == Mode.Trash) return trash.State.OpenBin != null && trash.State.OpenBin.IsHidden(item);
            if (Current == Mode.Container)
            {
                HeistState state = heist.State;
                return state != null && state.BrowsingFixture >= 0 && state.Fixtures[state.BrowsingFixture].IsHidden(item);
            }
            return false;
        }

        /// <summary>
        /// Lo tapado de una grilla que se está revisando (basura o mueble recién abierto), con lo que le falta a la
        /// próxima cosa para revelarse; null si esa grilla no tiene nada tapado.
        /// </summary>
        private System.Collections.Generic.List<GridItem> CoverOf(GridInventory grid, out float progress)
        {
            progress = -1f;
            if (grid == null) return null;
            if (Current == Mode.Trash && trash.State.OpenBin != null && trash.State.OpenBin.Grid == grid)
            {
                progress = TrashSystem.RevealProgress(trash.State, trash.Tuning);
                return trash.State.OpenBin.Hidden;
            }
            if (Current == Mode.Container && grid == ContainerGrid)
            {
                progress = HeistSystem.RevealProgress(heist.State, heist.Tuning);
                return heist.State.Fixtures[heist.State.BrowsingFixture].Hidden;
            }
            return null;
        }

        /// <summary>"Revisando…" mientras quede algo tapado; si no, lo que vale.</summary>
        private static string SearchingOr(System.Collections.Generic.List<GridItem> hidden, string otherwise) =>
            hidden != null && hidden.Count > 0
                ? $"Revisando… {(hidden.Count == 1 ? "queda 1" : "quedan " + hidden.Count)} por ver"
                : otherwise;

        /// <summary>Lo que vale lo ya revelado (lo tapado no se sabe).</summary>
        private static int RevealedValue(GridInventory grid, System.Collections.Generic.List<GridItem> hidden)
        {
            int total = 0;
            foreach (GridItem item in grid.Items)
            {
                if (hidden == null || !hidden.Contains(item)) total += item.Value;
            }
            return total;
        }

        /// <summary>Hay algo ya revelado para tomar.</summary>
        private static bool AnyRevealed(GridInventory grid, System.Collections.Generic.List<GridItem> hidden) =>
            !grid.IsEmpty && (hidden == null || hidden.Count < grid.Count);

        private bool TryItemAt(Vector2 point, out int panel, out GridItem item)
        {
            for (int i = 0; i < panelCount; i++)
            {
                if (!panels[i].Area.Contains(point)) continue;
                Vector2Int cell = CellAt(panels[i].Area, point);
                item = panels[i].Grid.ItemAt(cell.x, cell.y);
                panel = i;
                return item != null && !Covered(item);
            }
            panel = -1;
            item = null;
            return false;
        }

        private void HandleMouse(Event e)
        {
            if (animation != null || menuItem != null) return;
            if (e.type == EventType.MouseDown && (e.button == 0 || e.button == 1))
            {
                if (!TryItemAt(e.mousePosition, out int i, out GridItem item)) return;
                if (e.button == 1)
                {
                    // Menú: Abrir (paquetes) y Pasar (con dos grillas)
                    menuItem = item;
                    menuGrid = panels[i].Grid;
                    menuAt = e.mousePosition;
                }
                else if (GameOptions.QuickTransfer || e.clickCount == 2)
                {
                    CancelDrag();
                    QuickMove(panels[i].Grid, item);
                }
                else
                {
                    Vector2Int cell = CellAt(panels[i].Area, e.mousePosition);
                    dragFrom = panels[i].Grid;
                    dragItem = item;
                    dragRotated = item.Rotated;
                    grab = cell - new Vector2Int(item.X, item.Y);
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && dragItem != null)
            {
                for (int i = 0; i < panelCount; i++)
                {
                    if (!panels[i].Area.Contains(e.mousePosition)) continue;
                    Vector2Int cell = CellAt(panels[i].Area, e.mousePosition) - grab;
                    Move(dragFrom, dragItem, panels[i].Grid, cell.x, cell.y, dragRotated);
                    break;
                }
                CancelDrag();
                e.Use();
            }
        }

        /// <summary>Barrido: con G apretada, todo lo que toca el mouse pasa al otro lado.</summary>
        private void HandleSweep(Event e)
        {
            if (!Input.GetKey(GameOptions.SweepKey) || dragItem != null || menuItem != null || panelCount < 2)
            {
                lastSwept = null;
                return;
            }
            if (e.type != EventType.Repaint && e.type != EventType.MouseMove && e.type != EventType.MouseDrag) return;
            if (!TryItemAt(e.mousePosition, out int i, out GridItem item) || item == lastSwept) return;
            lastSwept = item;
            QuickMove(panels[i].Grid, item);
        }

        private string[] MenuOptions()
        {
            var options = new System.Collections.Generic.List<string>();
            if (menuItem.Item.Opens && Current != Mode.Fence) options.Add("Abrir");
            if (panelCount >= 2) options.Add("Pasar");
            options.Add("Cancelar");
            return options.ToArray();
        }

        private Rect MenuRow(int index) => new Rect(menuAt.x + 4, menuAt.y + 4 + index * 30, 150, 28);

        private void HandleMenu(Event e)
        {
            if (menuItem == null || e.type != EventType.MouseDown) return;
            string[] options = MenuOptions();
            for (int k = 0; k < options.Length; k++)
            {
                if (!MenuRow(k).Contains(e.mousePosition)) continue;
                Choose(options[k]);
                e.Use();
                return;
            }
            menuItem = null;
            e.Use();
        }

        private void Choose(string option)
        {
            GridItem item = menuItem;
            GridInventory grid = menuGrid;
            menuItem = null;
            if (item == null || !grid.Contains(item)) return;
            switch (option)
            {
                case "Abrir":
                    if (trash != null) trash.OpenPackage(grid, item);
                    break;
                case "Pasar":
                    QuickMove(grid, item);
                    break;
            }
        }

        private void DrawMenu()
        {
            if (menuItem == null) return;
            string[] options = MenuOptions();
            var back = new Rect(menuAt.x, menuAt.y, 158, options.Length * 30 + 8);
            GUI.Box(back, GUIContent.none, panelStyle);
            Vector2 mouse = Event.current.mousePosition;
            for (int k = 0; k < options.Length; k++)
            {
                Rect row = MenuRow(k);
                if (row.Contains(mouse) || DemoMenuHighlight == options[k])
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(1f, 0.62f, 0.25f, 0.9f);
                    GUI.DrawTexture(row, white);
                    GUI.color = previous;
                }
                GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 12, 22), options[k], text);
            }
            if (DemoMenuHighlight != null) DrawCursor(MenuRow(System.Array.IndexOf(options, DemoMenuHighlight)).center);
        }

        /// <summary>Demo grabada: la opción del menú que se ve resaltada.</summary>
        public string DemoMenuHighlight { get; set; }

        /// <summary>Demo grabada: abre el menú del clic derecho sobre un objeto.</summary>
        public void DemoOpenMenu(GridInventory grid, GridItem item)
        {
            for (int i = 0; i < panelCount; i++)
            {
                if (panels[i].Grid != grid) continue;
                Rect r = ItemRect(panels[i].Area, item.X, item.Y, item.Width, item.Height);
                menuAt = r.center;
            }
            menuItem = item;
            menuGrid = grid;
        }

        /// <summary>Demo grabada: elige una opción del menú abierto.</summary>
        public void DemoChoose(string option)
        {
            DemoMenuHighlight = null;
            Choose(option);
        }

        /// <summary>Demo grabada: pasa un objeto al otro lado (como un doble clic).</summary>
        public bool DemoQuickMove(GridInventory from, GridItem item) => QuickMove(from, item);

        private void EnsureStyles()
        {
            if (panelStyle != null) return;
            white = Solid(Color.white);
            dim = Solid(new Color(0f, 0f, 0f, 0.45f));
            cellTexture = Solid(new Color(1f, 1f, 1f, 0.08f));
            panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            panelStyle.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.92f));
            text = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            text.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            small = new GUIStyle(text) { fontSize = 14, alignment = TextAnchor.UpperLeft };
            small.normal.textColor = new Color(0.78f, 0.8f, 0.84f);
            hint = new GUIStyle(small) { alignment = TextAnchor.UpperCenter };
            title = new GUIStyle(text) { fontSize = 19, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            itemName = new GUIStyle(text) { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            itemName.normal.textColor = Color.white;
            itemValue = new GUIStyle(text) { fontSize = 11, alignment = TextAnchor.LowerLeft };
            itemValue.normal.textColor = new Color(1f, 0.9f, 0.6f);
            itemCount = new GUIStyle(text) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
            itemCount.normal.textColor = Color.white;
            coverMark = new GUIStyle(text) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            coverMark.normal.textColor = new Color(1f, 1f, 1f, 0.22f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            button.normal.background = Solid(new Color(1f, 0.62f, 0.25f, 0.95f));
            button.hover.background = Solid(new Color(1f, 0.72f, 0.38f, 1f));
            button.normal.textColor = button.hover.textColor = new Color(0.08f, 0.06f, 0.05f);
            buttonHot = new GUIStyle(button);
            buttonHot.normal.background = button.hover.background;
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        /// <summary>Qué paga el reducidor: el precio de la etiqueta y el bono de la fama.</summary>
        private static string FenceTerms(float rate, float fameFactor)
        {
            int bonus = Mathf.RoundToInt((fameFactor - 1f) * 100f);
            string label = Mathf.Approximately(rate, 1f) ? "Paga el precio de la etiqueta" : $"Paga el {Mathf.RoundToInt(rate * 100f)} % de la etiqueta";
            return label + (bonus > 0 ? $" + {bonus} % por tu fama." : ".");
        }
    }
}
