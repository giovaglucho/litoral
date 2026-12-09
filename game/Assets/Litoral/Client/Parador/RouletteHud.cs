using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// Lo que se ve de la ruleta del Parador (H3.2 parte B; con fichas desde la sesión 19): el menú Jugar / Cambiar al
    /// acercarse a la mesa; la ventana de jugar (cuenta regresiva, tablero, las fichas que tenés con su cantidad, apuesta
    /// total, la rueda con la bolilla y el resultado) y la de cambiar (pestañas Fichas y Dinero); el cartel de los premios
    /// grandes.
    /// </summary>
    public sealed class RouletteHud : MonoBehaviour
    {
        private const float WindowWidth = 1200f, PlayHeight = 548f, ExchangeHeight = 588f;
        private const float Cell = 54f, Row = 50f, Zero = 54f, Outside = 44f;
        private static readonly Color RedCell = new Color32(160, 32, 26, 255);
        private static readonly Color BlackCell = new Color32(22, 22, 26, 255);
        private static readonly Color GreenCell = new Color32(18, 112, 52, 255);
        private static readonly Color Felt = new Color32(16, 74, 40, 240);
        private static readonly Color Gold = new Color32(242, 196, 74, 255);

        [SerializeField] private RouletteController roulette;
        [SerializeField] private ParadorController parador;
        [SerializeField] private RouletteWheel wheel;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || roulette.Tuning == null) return;
            if (view == null) view = Camera.main;
            GUI.depth = -10;
            HudKit.Begin();
            if (!parador.Travel.Active)
            {
                if (roulette.IsOpen) DrawWindow();
                else if (!ModalUi.Open && roulette.Near && parador.CanUse) DrawMenu();
            }
            DrawBigWin();
        }

        private void DrawMenu()
        {
            if (view == null) return;
            Vector3 screen = view.WorldToScreenPoint(roulette.SeatPosition + Vector3.up * 1.4f);
            if (screen.z <= 0f) return;
            Rect rect = ObjectMenu.Open(screen, "Ruleta · la timba", 2);
            float row = ObjectMenu.FirstRow(rect);
            row = ObjectMenu.Row(rect, row, roulette.Selected == 0, "Jugar", Countdown(), true);
            ObjectMenu.Row(rect, row, roulette.Selected == 1, "Cambiar", "fichas ↔ efectivo, 1 a 1", true);
        }

        // ------------------------------------------------------------------ ventana

        private void DrawWindow()
        {
            float height = roulette.Open == RouletteController.Window.Exchange ? ExchangeHeight : PlayHeight;
            var rect = new Rect((HudKit.W - WindowWidth) / 2f, (HudKit.H - height) / 2f, WindowWidth, height);
            HudKit.Frame(rect, HudKit.Orange, 12, HudKit.InkSolid);
            if (roulette.Open == RouletteController.Window.Exchange) DrawExchange(rect);
            else DrawPlay(rect);
        }

        private void DrawPlay(Rect rect)
        {
            float x = rect.x + 28f, y = rect.y + 22f;
            HudKit.Label(new Rect(x, y, 600f, 40f), "RULETA · JUGAR", HudKit.Text(30, true, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, y - 2f, WindowWidth - 28f, 22f), "Apuesta total", HudKit.Text(15, false, false, TextAnchor.MiddleRight), HudKit.CreamDim);
            HudKit.Label(new Rect(rect.x, y + 18f, WindowWidth - 28f, 26f), ParadorController.Money(roulette.Table.Total),
                HudKit.Text(24, true, true, TextAnchor.MiddleRight), HudKit.Orange);
            DrawCountdown(new Rect(x + 340f, y - 4f, 440f, 46f));
            y += 58f;

            // El paño con el tablero
            float boardWidth = Zero + Cell * 12f;
            var felt = new Rect(x, y, boardWidth + 28f, Row * 3f + Outside * 2f + 34f);
            HudKit.Panel(felt, Felt, 8);
            DrawBoard(x + 14f, y + 14f);
            y = felt.yMax + 14f;

            // Las fichas que tenés (se juega solo con fichas)
            HudKit.Label(new Rect(x, y, 90f, 46f), "Tus fichas", HudKit.Text(16, true, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            float cx = x + 92f;
            for (int i = 0; i < roulette.Tuning.ChipCount; i++)
            {
                var slot = new Rect(cx, y, 122f, 46f);
                int owned = roulette.Owned(i);
                bool active = i == roulette.ChipIndex;
                HudKit.Panel(slot, active ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.35f) : new Color(1f, 1f, 1f, 0.07f), 8);
                if (active) GUI.Box(slot, GUIContent.none, HudKit.RingStyle(HudKit.Orange, 8, 2));
                DrawChip(new Vector2(slot.x + 22f, slot.center.y), i, 17f, owned > 0 ? 1f : 0.35f);
                HudKit.Label(new Rect(slot.x + 44f, slot.y + 3f, 76f, 22f), "×" + owned, HudKit.Text(17, true, true, TextAnchor.MiddleLeft),
                    owned > 0 ? HudKit.Cream : HudKit.CreamDim);
                HudKit.Key(new Rect(slot.xMax - 26f, slot.y + 4f, 20f, 18f), (i + 1).ToString(), active);
                HudKit.Label(new Rect(slot.x + 44f, slot.y + 24f, 76f, 18f), ParadorController.Money(roulette.Tuning.ChipValues[i]),
                    HudKit.Text(13, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
                if (GUI.Button(slot, GUIContent.none, GUIStyle.none)) roulette.SetChip(i);
                cx += 130f;
            }
            y += 56f;

            // Lo que pasó
            float lineWidth = boardWidth + 28f;
            string result = roulette.Table.Spinning && roulette.Table.Stake > 0 ? "La bolilla está girando…"
                : !string.IsNullOrEmpty(roulette.Feedback) ? roulette.Feedback
                : roulette.OwnedValue == 0 && roulette.Table.Total == 0 ? "No tenés fichas: se compran en Cambiar (Tab) con el efectivo encima." : null;
            if (!string.IsNullOrEmpty(result))
            {
                bool good = roulette.Table.Spinning || roulette.FeedbackGood || string.IsNullOrEmpty(roulette.Feedback);
                HudKit.Label(new Rect(x, y, lineWidth, 46f), result, HudKit.Text(18, true, false, TextAnchor.UpperLeft, true),
                    roulette.Table.Spinning || string.IsNullOrEmpty(roulette.Feedback) ? HudKit.Cream : good ? HudKit.Green : HudKit.Red);
            }

            // La barra de teclas, como en el género
            DrawControls(new Rect(rect.x + 20f, rect.yMax - 54f, WindowWidth - 40f, 38f), new[]
            {
                ("Esc", "volver"), ("X", "sacar todo"), ("clic", "poner ficha"), ("clic der.", "sacar ficha"), ("Tab", "cambiar fichas"),
            }, new[] { "cerrar", "borrar", null, null, "cambiar" });

            // La rueda, el último número y el resultado
            float right = x + boardWidth + 28f + 30f;
            float radius = Mathf.Min(122f, (rect.xMax - 28f - right) / 2f);
            Vector2 center = new Vector2(right + (rect.xMax - 28f - right) / 2f, rect.y + 86f + radius);
            DrawWheel(center, radius);
            DrawLast(new Rect(center.x - 130f, center.y + radius + 14f, 260f, 52f));
            DrawResult(new Rect(center.x - 170f, center.y + radius + 74f, 340f, 62f));
        }

        /// <summary>La barra de abajo con las teclas (clic en una con id la usa).</summary>
        private void DrawControls(Rect bar, (string key, string label)[] items, string[] ids)
        {
            HudKit.Panel(bar, new Color(1f, 1f, 1f, 0.06f), 8);
            float total = 0f;
            GUIStyle style = HudKit.Text(15, false, false, TextAnchor.MiddleLeft);
            var widths = new float[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                float key = Mathf.Max(24f, HudKit.Width(items[i].key, HudKit.Text(13, true, true)) + 12f);
                widths[i] = key + 6f + HudKit.Width(items[i].label, style) + 30f;
                total += widths[i];
            }
            float cx = bar.x + (bar.width - total) / 2f;
            for (int i = 0; i < items.Length; i++)
            {
                float key = Mathf.Max(24f, HudKit.Width(items[i].key, HudKit.Text(13, true, true)) + 12f);
                var area = new Rect(cx, bar.y, widths[i] - 20f, bar.height);
                bool hot = ids[i] != null && (area.Contains(Event.current.mousePosition) || ParadorHud.Highlight == ids[i]);
                HudKit.Key(new Rect(cx, bar.y + (bar.height - 24f) / 2f, key, 24f), items[i].key, hot);
                HudKit.Label(new Rect(cx + key + 6f, bar.y, widths[i] - key, bar.height), items[i].label, style, hot ? HudKit.Orange : HudKit.Cream);
                if (ids[i] != null && GUI.Button(area, GUIContent.none, GUIStyle.none))
                {
                    if (ids[i] == "cerrar") roulette.Close();
                    else if (ids[i] == "borrar") roulette.ClearBets();
                    else if (ids[i] == "cambiar") roulette.Show(roulette.Open == RouletteController.Window.Play ? RouletteController.Window.Exchange : RouletteController.Window.Play);
                }
                cx += widths[i];
            }
        }

        /// <summary>Mientras se ve el resultado: GANADORES o SIN PREMIO.</summary>
        private void DrawResult(Rect rect)
        {
            RouletteState table = roulette.Table;
            if (table.Phase != RoulettePhase.Result || table.Stake <= 0) return;
            bool won = table.Payout > 0;
            HudKit.Panel(rect, won ? HudKit.GoodBack : new Color(0.35f, 0.08f, 0.06f, 0.9f), 10);
            HudKit.Label(new Rect(rect.x, rect.y + 4f, rect.width, 30f), won ? "GANASTE" : "SIN PREMIO", HudKit.Text(24, true, true, TextAnchor.MiddleCenter),
                won ? Gold : HudKit.Cream);
            HudKit.Label(new Rect(rect.x, rect.y + 34f, rect.width, 24f),
                won ? $"{ParadorController.Money(table.Payout)} en fichas" : $"se fueron {ParadorController.Money(table.Stake)} en fichas",
                HudKit.Text(17, false, false, TextAnchor.MiddleCenter), HudKit.Cream);
        }

        // ------------------------------------------------------------------ cambiar

        private void DrawExchange(Rect rect)
        {
            float x = rect.x + 28f, y = rect.y + 22f;
            HudKit.Label(new Rect(x, y, 600f, 40f), "RULETA · CAMBIAR", HudKit.Text(30, true, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, y + 6f, WindowWidth - 28f, 26f), $"Efectivo encima  {ParadorController.Money(roulette.Bag.Cash)}",
                HudKit.Text(18, true, true, TextAnchor.MiddleRight), HudKit.Orange);
            y += 56f;

            // Pestañas
            bool buy = roulette.BuyTab;
            if (Tab(new Rect(x, y, 220f, 44f), "FICHAS", "comprar", buy, "fichas")) roulette.SetTab(true);
            if (Tab(new Rect(x + 230f, y, 220f, 44f), "DINERO", "vender", !buy, "dinero")) roulette.SetTab(false);
            HudKit.Label(new Rect(x + 470f, y, 640f, 44f),
                buy ? "Comprás fichas con el efectivo que llevás encima, 1 a 1 y sin comisión. La plata del banco no sirve: sacala del cajero."
                    : "Cambiás tus fichas por efectivo, 1 a 1. El efectivo ocupa lugar: hasta $ 25.000 por casilla.",
                HudKit.Text(15, false, false, TextAnchor.MiddleLeft, true), HudKit.CreamDim);
            y += 62f;

            // Una fila por ficha
            for (int i = 0; i < roulette.Tuning.ChipCount; i++)
            {
                var row = new Rect(x, y, WindowWidth - 56f, 50f);
                HudKit.Panel(row, new Color(1f, 1f, 1f, i % 2 == 0 ? 0.07f : 0.04f), 8);
                DrawChip(new Vector2(row.x + 30f, row.center.y), i, 18f, 1f);
                LootItem chip = roulette.Tuning.Chip(i);
                HudKit.Label(new Rect(row.x + 60f, row.y, 240f, row.height), ParadorController.Money(chip.Value),
                    HudKit.Text(20, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
                HudKit.Label(new Rect(row.x + 210f, row.y, 160f, row.height), ItemColors.RarityName(chip.Rarity),
                    HudKit.Text(15, false, false, TextAnchor.MiddleLeft), ItemColors.Edge(chip.Rarity));
                HudKit.Label(new Rect(row.x + 330f, row.y, 160f, row.height), $"tenés {roulette.Owned(i)}",
                    HudKit.Text(16, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
                int qty = roulette.Quantities[i];
                float qx = row.x + 500f;
                if (ParadorHud.Button(new Rect(qx, row.y + 6f, 38f, 38f), "−", null, "menos" + i)) roulette.SetQuantity(i, qty - (Event.current.shift ? 10 : 1));
                HudKit.Panel(new Rect(qx + 46f, row.y + 6f, 90f, 38f), new Color(0f, 0f, 0f, 0.35f), 6);
                HudKit.Label(new Rect(qx + 46f, row.y + 6f, 90f, 38f), qty.ToString(), HudKit.Text(22, true, true, TextAnchor.MiddleCenter),
                    qty > 0 ? HudKit.Orange : HudKit.CreamDim);
                if (ParadorHud.Button(new Rect(qx + 144f, row.y + 6f, 38f, 38f), "+", null, "mas" + i)) roulette.SetQuantity(i, qty + (Event.current.shift ? 10 : 1));
                if (ParadorHud.Button(new Rect(qx + 190f, row.y + 6f, 70f, 38f), "máx", null, "max" + i)) roulette.SetQuantity(i, roulette.MaxQuantity(i));
                HudKit.Label(new Rect(qx + 280f, row.y, 300f, row.height), qty > 0 ? "= " + ParadorController.Money(qty * chip.Value) : "",
                    HudKit.Text(18, true, false, TextAnchor.MiddleLeft), HudKit.Cream);
                y += 56f;
            }
            y += 8f;

            // Total, lugar y confirmar
            int cash = roulette.ExchangeCash;
            RouletteRefusal check = roulette.ExchangeCheck;
            string total = cash == 0 ? (buy ? "Elegí cuántas fichas comprar (− y +; con Shift, de a 10)." : "Elegí cuántas fichas vender (− y +; con Shift, de a 10).")
                : buy ? $"Pagás {ParadorController.Money(cash)} en efectivo" : $"Recibís {ParadorController.Money(cash)} en efectivo";
            HudKit.Label(new Rect(x, y, 640f, 30f), total, HudKit.Text(20, true, false, TextAnchor.MiddleLeft), HudKit.Cream);
            HudKit.Label(new Rect(x, y + 30f, 640f, 24f), $"Lugar en la mochila: {roulette.FreeCells} casillas libres · fichas: 100 por casilla",
                HudKit.Text(15, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            string why = cash > 0 && check != RouletteRefusal.None ? roulette.RefusalText(check) : roulette.Feedback;
            if (!string.IsNullOrEmpty(why))
            {
                bool good = cash == 0 && roulette.FeedbackGood;
                HudKit.Label(new Rect(x, y + 56f, 700f, 26f), why, HudKit.Text(17, true, false, TextAnchor.MiddleLeft), good ? HudKit.Green : HudKit.Red);
            }
            bool can = cash > 0 && check == RouletteRefusal.None;
            var confirm = new Rect(rect.xMax - 28f - 300f, y + 4f, 300f, 50f);
            if (ParadorHud.Button(confirm, buy ? "Comprar fichas" : "Cambiar por efectivo", "Enter", "confirmar", can) && can) roulette.ConfirmExchange();

            DrawControls(new Rect(rect.x + 20f, rect.yMax - 54f, WindowWidth - 40f, 38f), new[]
            {
                ("Esc", "cerrar"), ("Enter", "confirmar"), ("Shift", "de a 10"), ("Tab", "jugar"),
            }, new[] { "cerrar", null, null, "cambiar" });
        }

        private static bool Tab(Rect rect, string title, string detail, bool active, string id)
        {
            bool hover = rect.Contains(Event.current.mousePosition) || ParadorHud.Highlight == id;
            HudKit.Panel(rect, active ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.45f) : new Color(1f, 1f, 1f, hover ? 0.16f : 0.07f), 8);
            if (active) GUI.Box(rect, GUIContent.none, HudKit.RingStyle(HudKit.Orange, 8, 2));
            HudKit.Label(new Rect(rect.x + 16f, rect.y, rect.width, rect.height), title, HudKit.Text(20, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, rect.y, rect.width - 16f, rect.height), detail, HudKit.Text(14, false, false, TextAnchor.MiddleRight), HudKit.CreamDim);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        /// <summary>"Apuestas abiertas · 0:13", "No va más · está girando" o "Pagando · salió el 14".</summary>
        private string Countdown()
        {
            RouletteState table = roulette.Table;
            if (table.Spinning) return "no va más · está girando";
            if (table.Phase == RoulettePhase.Result) return $"salió el {table.Number} · nueva tirada en {roulette.SecondsLeft} s";
            return $"apuestas abiertas · {Clock(roulette.SecondsLeft)}";
        }

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        private void DrawCountdown(Rect rect)
        {
            RouletteState table = roulette.Table;
            int left = roulette.SecondsLeft;
            bool hurry = table.Open && left <= 5;
            Color back = table.Spinning ? new Color(0.45f, 0.08f, 0.06f, 0.9f)
                : table.Phase == RoulettePhase.Result ? new Color(0.3f, 0.22f, 0.05f, 0.9f)
                : hurry ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.45f) : new Color(1f, 1f, 1f, 0.1f);
            HudKit.Panel(rect, back, 10);
            string label = table.Spinning ? "NO VA MÁS · GIRANDO" : table.Phase == RoulettePhase.Result ? "PAGANDO · NUEVA TIRADA EN" : "HAGAN SUS APUESTAS";
            HudKit.Label(new Rect(rect.x + 16f, rect.y, rect.width - 120f, rect.height), label, HudKit.Text(18, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            if (!table.Spinning)
                HudKit.Label(new Rect(rect.xMax - 110f, rect.y, 96f, rect.height), table.Open ? Clock(left) : left + " s", HudKit.Text(30, true, true, TextAnchor.MiddleRight),
                    hurry ? Gold : HudKit.Cream);
        }

        private void DrawBoard(float x0, float y0)
        {
            DrawCell(new Rect(x0, y0, Zero, Row * 3f), RouletteBet.On(0), "0", GreenCell, "n0");
            for (int col = 0; col < 12; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    int n = 3 * (col + 1) - row;
                    DrawCell(new Rect(x0 + Zero + col * Cell, y0 + row * Row, Cell, Row), RouletteBet.On(n), n.ToString(),
                        RouletteSystem.IsRed(n) ? RedCell : BlackCell, "n" + n);
                }
            }
            float y = y0 + Row * 3f;
            var dozens = new[] { RouletteBetKind.Dozen1, RouletteBetKind.Dozen2, RouletteBetKind.Dozen3 };
            string[] dozenNames = { "1ª docena", "2ª docena", "3ª docena" };
            for (int i = 0; i < 3; i++)
                DrawCell(new Rect(x0 + Zero + i * Cell * 4f, y, Cell * 4f, Outside), new RouletteBet(dozens[i]), dozenNames[i], Felt, "d" + (i + 1));
            y += Outside;
            var outside = new[]
            {
                (RouletteBetKind.Low, "1–18", "bajo"), (RouletteBetKind.Even, "PAR", "par"), (RouletteBetKind.Red, "ROJO", "rojo"),
                (RouletteBetKind.Black, "NEGRO", "negro"), (RouletteBetKind.Odd, "IMPAR", "impar"), (RouletteBetKind.High, "19–36", "alto"),
            };
            for (int i = 0; i < outside.Length; i++)
            {
                (RouletteBetKind kind, string label, string id) = outside[i];
                Color back = kind == RouletteBetKind.Red ? RedCell : kind == RouletteBetKind.Black ? BlackCell : Felt;
                DrawCell(new Rect(x0 + Zero + i * Cell * 2f, y, Cell * 2f, Outside), new RouletteBet(kind), label, back, id);
            }
        }

        private void DrawCell(Rect rect, RouletteBet bet, string label, Color back, string id)
        {
            bool hover = rect.Contains(Event.current.mousePosition) || ParadorHud.Highlight == id;
            var inner = new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f);
            HudKit.Fill(inner, hover ? Color.Lerp(back, Color.white, 0.18f) : back);
            GUI.Box(rect, GUIContent.none, HudKit.RingStyle(new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, 0.55f), 2, 1));
            RouletteState table = roulette.Table;
            int amount = table.Amount(bet);
            bool straight = bet.Kind == RouletteBetKind.Straight && bet.Number != 0;
            // Con ficha, el número se corre a la izquierda para que la ficha no lo tape.
            Rect text = amount > 0 && straight ? new Rect(rect.x, rect.y, rect.width - 24f, rect.height) : rect;
            HudKit.Label(text, label, HudKit.Text(bet.Kind == RouletteBetKind.Straight ? 19 : 16, true, true, TextAnchor.MiddleCenter), HudKit.Cream);
            if (table.Phase == RoulettePhase.Result && RouletteSystem.Wins(bet, table.Number))
                GUI.Box(rect, GUIContent.none, HudKit.RingStyle(Gold, 4, 3));
            if (amount > 0)
            {
                Vector2 at = straight ? new Vector2(rect.xMax - 15f, rect.center.y) : new Vector2(rect.xMax - 18f, rect.center.y);
                DrawChip(at, table.TopChip(bet), 13f, 1f, Short(amount));
            }

            Event e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                if (e.button == 0) roulette.Bet(bet);
                else if (e.button == 1) roulette.Unbet(bet);
                e.Use();
            }
        }

        /// <summary>Una ficha redonda del color de su rareza, con su valor corto (o <paramref name="text"/>).</summary>
        private void DrawChip(Vector2 center, int chip, float radius, float alpha, string text = null)
        {
            if (chip < 0) chip = 0;
            LootItem item = roulette.Tuning.Chip(chip);
            Color fill = ItemColors.For(item.Rarity), edge = ItemColors.Edge(item.Rarity);
            var rect = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            int r = Mathf.RoundToInt(radius);
            HudKit.Panel(rect, new Color(fill.r, fill.g, fill.b, alpha), r);
            GUI.Box(rect, GUIContent.none, HudKit.RingStyle(new Color(edge.r, edge.g, edge.b, alpha), r, 3));
            HudKit.Label(rect, text ?? Short(item.Value), HudKit.Text(radius >= 16f ? 13 : 11, true, true, TextAnchor.MiddleCenter),
                new Color(1f, 1f, 1f, alpha));
        }

        private static string Short(int amount)
        {
            if (amount < 1000) return amount.ToString();
            if (amount % 1000 == 0) return amount / 1000 + "k";
            return (amount / 1000f).ToString("0.#") + "k";
        }

        // ------------------------------------------------------------------ la rueda

        private void DrawWheel(Vector2 center, float radius)
        {
            if (wheel == null) return;
            var area = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            HudKit.Panel(new Rect(area.x - 6f, area.y - 6f, area.width + 12f, area.height + 12f), new Color(0f, 0f, 0f, 0.5f), Mathf.RoundToInt(radius + 6f));
            Matrix4x4 saved = GUI.matrix;
            Vector2 pivot = GUI.matrix.MultiplyPoint3x4(new Vector3(center.x, center.y, 0f));
            GUIUtility.RotateAroundPivot(wheel.WheelAngle, pivot);
            GUI.DrawTexture(area, wheel.FaceTexture);
            GUI.matrix = saved;
            GUIStyle number = HudKit.Text(11, true, true, TextAnchor.MiddleCenter);
            for (int k = 0; k < 37; k++)
            {
                float a = (RouletteWheel.PocketAngle(k) - wheel.WheelAngle) * Mathf.Deg2Rad;
                float r = radius * (RouletteWheel.PocketRadius + 0.005f);
                var p = new Vector2(center.x + Mathf.Cos(a) * r, center.y - Mathf.Sin(a) * r);
                HudKit.Label(new Rect(p.x - 12f, p.y - 8f, 24f, 16f), RouletteSystem.WheelOrder[k].ToString(), number, HudKit.Cream);
            }
            float b = wheel.BallAngle * Mathf.Deg2Rad;
            float br = radius * (wheel.BallRadius > RouletteWheel.PocketRadius + 0.01f ? wheel.BallRadius : RouletteWheel.PocketRadius + 0.09f);
            var ball = new Vector2(center.x + Mathf.Cos(b) * br, center.y - Mathf.Sin(b) * br);
            HudKit.Panel(new Rect(ball.x - 7f, ball.y - 7f, 14f, 14f), new Color(0.97f, 0.96f, 0.92f, 1f), 7);
            GUI.Box(new Rect(ball.x - 7f, ball.y - 7f, 14f, 14f), GUIContent.none, HudKit.RingStyle(HudKit.Dark, 7, 1));
        }

        private void DrawLast(Rect rect)
        {
            RouletteState table = roulette.Table;
            if (table.Spinning || !table.Settled) return;
            int n = table.Number;
            Color back = n == 0 ? GreenCell : RouletteSystem.IsRed(n) ? RedCell : BlackCell;
            HudKit.Panel(rect, back, 10);
            GUI.Box(rect, GUIContent.none, HudKit.RingStyle(Gold, 10, 2));
            HudKit.Label(rect, $"{n}  {RouletteController.ColorName(n).ToUpperInvariant()}", HudKit.Text(30, true, true, TextAnchor.MiddleCenter), HudKit.Cream);
        }

        // ------------------------------------------------------------------ premio grande

        private void DrawBigWin()
        {
            float age = Time.time - roulette.BigWinTime;
            if (age < 0f || age > 6f) return;
            float alpha = Mathf.Clamp01(Mathf.Min(age / 0.25f, (6f - age) / 0.6f));
            var rect = new Rect((HudKit.W - 760f) / 2f, 24f, 760f, 112f);
            HudKit.Panel(rect, new Color(0.3f, 0.2f, 0.04f, 0.92f * alpha), 12);
            GUI.Box(rect, GUIContent.none, HudKit.RingStyle(new Color(Gold.r, Gold.g, Gold.b, alpha), 12, 3));
            HudKit.Label(new Rect(rect.x, rect.y + 14f, rect.width, 46f), "¡PREMIO GRANDE EN LA TIMBA!",
                HudKit.Text(38, true, true, TextAnchor.MiddleCenter), new Color(Gold.r, Gold.g, Gold.b, alpha));
            HudKit.Label(new Rect(rect.x, rect.y + 66f, rect.width, 32f),
                $"Salió el {roulette.BigWinNumber}: {ParadorController.Money(roulette.BigWinAmount)} en fichas",
                HudKit.Text(22, true, false, TextAnchor.MiddleCenter), new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, alpha));
        }
    }
}
