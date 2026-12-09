using System.Collections.Generic;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// Lo que se ve de la ruleta del Parador (H3.2 parte B, por tiradas desde la sesión 19): el menú al acercarse a la mesa,
    /// la cuenta regresiva de la tirada, el tablero de apuestas (clic pone la ficha, clic derecho la saca), la rueda girando
    /// con la bolilla y el cartel de los premios grandes.
    /// </summary>
    public sealed class RouletteHud : MonoBehaviour
    {
        private const float WindowWidth = 1200f, WindowHeight = 600f;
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
            Rect rect = ObjectMenu.Open(screen, "Ruleta · la timba", 1);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, "Jugar", Countdown(), true);
        }

        // ------------------------------------------------------------------ ventana

        private void DrawWindow()
        {
            var rect = new Rect((HudKit.W - WindowWidth) / 2f, (HudKit.H - WindowHeight) / 2f, WindowWidth, WindowHeight);
            HudKit.Frame(rect, HudKit.Orange, 12, HudKit.InkSolid);
            float x = rect.x + 28f, y = rect.y + 22f;
            HudKit.Label(new Rect(x, y, 600f, 40f), "RULETA · LA TIMBA", HudKit.Text(30, true, true), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, y + 6f, WindowWidth - 28f, 26f), $"Efectivo encima  {ParadorController.Money(parador.Bag.Cash)}",
                HudKit.Text(18, true, true, TextAnchor.MiddleRight), HudKit.Orange);
            DrawCountdown(new Rect(x + 380f, y - 4f, 400f, 46f));
            y += 58f;

            // El paño con el tablero
            float boardWidth = Zero + Cell * 12f;
            var felt = new Rect(x, y, boardWidth + 28f, Row * 3f + Outside * 2f + 34f);
            HudKit.Panel(felt, Felt, 8);
            DrawBoard(x + 14f, y + 14f);
            y = felt.yMax + 16f;

            // Fichas
            HudKit.Label(new Rect(x, y, 70f, 40f), "Ficha", HudKit.Text(17, true, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            float cx = x + 70f;
            for (int i = 0; i < roulette.Chips.Count; i++)
            {
                var chip = new Rect(cx, y, 130f, 40f);
                bool active = i == roulette.ChipIndex;
                HudKit.Panel(chip, active ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.4f) : new Color(1f, 1f, 1f, 0.08f), 8);
                if (active) GUI.Box(chip, GUIContent.none, HudKit.RingStyle(HudKit.Orange, 8, 2));
                HudKit.Key(new Rect(chip.x + 10f, chip.y + 7f, 26f, 26f), (i + 1).ToString(), active);
                HudKit.Label(new Rect(chip.x + 42f, chip.y, 84f, 40f), ParadorController.Money(roulette.Chips[i]),
                    HudKit.Text(18, true, false, TextAnchor.MiddleLeft), HudKit.Cream);
                if (GUI.Button(chip, GUIContent.none, GUIStyle.none)) roulette.SetChip(i);
                cx += 140f;
            }
            HudKit.Label(new Rect(cx + 6f, y, 300f, 40f), "clic pone · clic derecho saca", HudKit.Text(14, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            y += 52f;

            // Lo apostado y lo que pasó
            float lineWidth = boardWidth + 28f;
            HudKit.Label(new Rect(x, y, lineWidth, 24f), BetSummary(), HudKit.Text(17, true, false, TextAnchor.MiddleLeft), HudKit.Cream);
            y += 30f;
            string result = roulette.Table.Spinning && roulette.Table.Stake > 0 ? "La bolilla está girando…" : roulette.Feedback;
            if (!string.IsNullOrEmpty(result))
            {
                bool good = roulette.Table.Spinning || roulette.FeedbackGood;
                HudKit.Label(new Rect(x, y, lineWidth, 28f), result, HudKit.Text(20, true, false, TextAnchor.MiddleLeft),
                    roulette.Table.Spinning ? HudKit.Cream : good ? HudKit.Green : HudKit.Red);
            }

            // Botones
            float by = rect.yMax - 62f;
            if (ParadorHud.Button(new Rect(x, by, 190f, 42f), "Sacar todo", "←", "borrar")) roulette.ClearBets();
            if (ParadorHud.Button(new Rect(rect.xMax - 28f - 130f, by, 130f, 42f), "Cerrar", "Esc", "cerrar")) roulette.Close();

            // La rueda y el último número
            float right = x + boardWidth + 28f + 30f;
            float radius = Mathf.Min(150f, (rect.xMax - 28f - right) / 2f);
            Vector2 center = new Vector2(right + (rect.xMax - 28f - right) / 2f, rect.y + 110f + radius);
            DrawWheel(center, radius);
            DrawLast(new Rect(center.x - 130f, center.y + radius + 18f, 260f, 64f));
            GUIStyle rules = HudKit.Text(14, false, false, TextAnchor.UpperCenter, true);
            string text = $"Paga: pleno ×{roulette.Tuning.StraightPayout} · docena ×{roulette.Tuning.DozenPayout} · color, par/impar y mitad ×{roulette.Tuning.EvenMoneyPayout}. "
                + $"Un solo cero. Gira sola cada {Mathf.RoundToInt(roulette.Tuning.BettingSeconds + roulette.Tuning.SpinSeconds)} s; sin tope.";
            HudKit.Label(new Rect(center.x - 170f, center.y + radius + 92f, 340f, 60f), text, rules, HudKit.CreamDim);
        }

        /// <summary>"Apuestas abiertas 0:23" o "No va más · girando".</summary>
        private string Countdown()
        {
            if (roulette.Table.Spinning) return "no va más · está girando";
            return $"apuestas abiertas · {Clock(roulette.SecondsLeft)}";
        }

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        private void DrawCountdown(Rect rect)
        {
            bool spinning = roulette.Table.Spinning;
            int left = roulette.SecondsLeft;
            bool hurry = !spinning && left <= 5;
            Color back = spinning ? new Color(0.45f, 0.08f, 0.06f, 0.9f) : hurry ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.45f) : new Color(1f, 1f, 1f, 0.1f);
            HudKit.Panel(rect, back, 10);
            string label = spinning ? "NO VA MÁS · GIRANDO" : "APUESTAS ABIERTAS";
            HudKit.Label(new Rect(rect.x + 16f, rect.y, rect.width - 120f, rect.height), label, HudKit.Text(18, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            if (!spinning)
                HudKit.Label(new Rect(rect.xMax - 110f, rect.y, 96f, rect.height), Clock(left), HudKit.Text(30, true, true, TextAnchor.MiddleRight),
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
            if (table.Settled && !table.Spinning && RouletteSystem.Wins(bet, table.Number))
                GUI.Box(rect, GUIContent.none, HudKit.RingStyle(Gold, 4, 3));
            if (amount > 0) DrawChip(straight ? new Vector2(rect.xMax - 15f, rect.center.y) : new Vector2(rect.xMax - 18f, rect.center.y), amount);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                if (e.button == 0) roulette.Bet(bet);
                else if (e.button == 1) roulette.Unbet(bet);
                e.Use();
            }
        }

        private static void DrawChip(Vector2 center, int amount)
        {
            var rect = new Rect(center.x - 13f, center.y - 13f, 26f, 26f);
            HudKit.Panel(rect, Gold, 13);
            GUI.Box(rect, GUIContent.none, HudKit.RingStyle(HudKit.Dark, 13, 2));
            HudKit.Label(rect, Short(amount), HudKit.Text(12, true, true, TextAnchor.MiddleCenter), HudKit.Dark);
        }

        private static string Short(int amount)
        {
            if (amount < 1000) return amount.ToString();
            if (amount % 1000 == 0) return amount / 1000 + "k";
            return (amount / 1000f).ToString("0.#") + "k";
        }

        private string BetSummary()
        {
            RouletteState table = roulette.Table;
            int total = table.Total;
            if (total == 0) return roulette.Table.Spinning ? "No apostaste en esta tirada" : "Sin apuestas · las fichas salen del efectivo encima";
            var parts = new List<string>();
            foreach (KeyValuePair<RouletteBet, int> pair in table.Bets) parts.Add($"{ParadorController.Money(pair.Value)} {Where(pair.Key)}");
            string list = parts.Count <= 3 ? string.Join(" · ", parts) : $"{parts.Count} apuestas";
            return $"Apuesta: {list}  (total {ParadorController.Money(total)})";
        }

        private static string Where(RouletteBet bet)
        {
            switch (bet.Kind)
            {
                case RouletteBetKind.Straight: return "al " + bet.Number;
                case RouletteBetKind.Dozen1: return "a la 1ª docena";
                case RouletteBetKind.Dozen2: return "a la 2ª docena";
                case RouletteBetKind.Dozen3: return "a la 3ª docena";
                case RouletteBetKind.Red: return "a ROJO";
                case RouletteBetKind.Black: return "a NEGRO";
                case RouletteBetKind.Even: return "a PAR";
                case RouletteBetKind.Odd: return "a IMPAR";
                case RouletteBetKind.Low: return "a 1–18";
                default: return "a 19–36";
            }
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
                $"Salió el {roulette.BigWinNumber}: {ParadorController.Money(roulette.BigWinAmount)} en efectivo",
                HudKit.Text(22, true, false, TextAnchor.MiddleCenter), new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, alpha));
        }
    }
}
