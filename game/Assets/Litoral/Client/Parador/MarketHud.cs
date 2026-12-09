using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// Lo que se ve de la computadora del Parador (H3.2 parte B): el menú al acercarse y la ventana del mercado negro con
    /// sus pestañas, la sección Básico (una tarjeta por cosa, con su precio) y la confirmación de compra.
    /// </summary>
    public sealed class MarketHud : MonoBehaviour
    {
        private const float WindowWidth = 940f, WindowHeight = 520f;
        private static readonly Color Money = new Color32(44, 120, 64, 255);

        [SerializeField] private MarketController market;
        [SerializeField] private ParadorController parador;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || market.Tuning == null || parador.Travel.Active) return;
            if (view == null) view = Camera.main;
            GUI.depth = -10;
            HudKit.Begin();
            if (market.IsOpen)
            {
                DrawWindow();
                return;
            }
            if (!ModalUi.Open && market.Near && parador.CanUse) DrawMenu();
        }

        private void DrawMenu()
        {
            if (view == null) return;
            Vector3 screen = view.WorldToScreenPoint(market.ComputerPosition + Vector3.up * 1.2f);
            if (screen.z <= 0f) return;
            Rect rect = ObjectMenu.Open(screen, "Computadora · mercado negro", 1);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, "Entrar", "equipo · se paga en efectivo", true);
        }

        private void DrawWindow()
        {
            var rect = new Rect((HudKit.W - WindowWidth) / 2f, (HudKit.H - WindowHeight) / 2f, WindowWidth, WindowHeight);
            HudKit.Frame(rect, HudKit.Orange, 12, HudKit.InkSolid);
            float x = rect.x + 28f, inner = WindowWidth - 56f, y = rect.y + 22f;
            HudKit.Label(new Rect(x, y, inner, 40f), "MERCADO NEGRO", HudKit.Text(34, true, true), HudKit.Cream);
            HudKit.Label(new Rect(x, y + 6f, inner, 26f), $"Efectivo encima  {ParadorController.Money(parador.Bag.Cash)}",
                HudKit.Text(18, true, true, TextAnchor.MiddleRight), HudKit.Orange);
            y += 52f;

            // Pestañas: solo Equipo está; las otras en gris con el motivo
            float tx = x;
            tx = DrawTab(tx, y, "EQUIPO", MarketController.Tab.Equipment, true);
            tx = DrawTab(tx, y, "VEHÍCULOS", MarketController.Tab.Vehicles, false);
            DrawTab(tx, y, "CONSTRUCCIÓN", MarketController.Tab.Building, false);
            y += 42f;
            HudKit.Label(new Rect(x, y, inner, 18f), "Vehículos: llega con los autos · Construcción: llega con la base",
                HudKit.Text(14, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            y += 30f;
            HudKit.Label(new Rect(x, y, inner, 22f), "BÁSICO", HudKit.Text(18, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            y += 30f;

            // Tarjetas: tres cosas y el nivel que viene
            const float gap = 14f;
            float cardWidth = (inner - gap * 3f) / 4f, cardHeight = 200f;
            for (int i = 0; i < MarketController.Basic.Length; i++)
                DrawCard(new Rect(x + i * (cardWidth + gap), y, cardWidth, cardHeight), i);
            DrawLocked(new Rect(x + 3 * (cardWidth + gap), y, cardWidth, cardHeight));
            y += cardHeight + 14f;

            GUIStyle small = HudKit.Text(14, false, false, TextAnchor.UpperLeft, true);
            string help = "Clic en el precio: comprar (pide confirmar) · Ctrl + clic: compra rápida · 1 2 3 y E con el teclado. "
                + "Se paga en efectivo. Lo comprado se pone en el momento: la mochila nueva reemplaza la vieja con lo que tenía adentro.";
            float hh = HudKit.Height(help, small, inner);
            HudKit.Label(new Rect(x, y, inner, hh), help, small, HudKit.CreamDim);
            y += hh + 8f;
            if (!string.IsNullOrEmpty(market.Feedback))
            {
                GUIStyle body = HudKit.Text(17, true, false, TextAnchor.UpperLeft, true);
                HudKit.Label(new Rect(x, y, inner - 160f, HudKit.Height(market.Feedback, body, inner - 160f)), market.Feedback, body,
                    market.FeedbackGood ? HudKit.Green : HudKit.Red);
            }
            if (ParadorHud.Button(new Rect(rect.xMax - 28f - 130f, rect.yMax - 58f, 130f, 40f), "Cerrar", "Esc", "cerrar")) market.Close();

            if (market.Confirming != null) DrawConfirm(rect, market.Confirming.Value);
        }

        private float DrawTab(float x, float y, string label, MarketController.Tab tab, bool available)
        {
            GUIStyle style = HudKit.Text(18, true, true, TextAnchor.MiddleCenter);
            float width = HudKit.Width(label, style) + 32f;
            var rect = new Rect(x, y, width, 34f);
            bool active = market.Current == tab;
            HudKit.Panel(rect, active ? HudKit.Orange : new Color(1f, 1f, 1f, 0.08f), 4);
            HudKit.Label(rect, label, style, active ? HudKit.Dark : (available ? HudKit.Cream : HudKit.CreamDim));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) market.SetTab(tab);
            return x + width + 8f;
        }

        private void DrawCard(Rect rect, int index)
        {
            MarketItem item = MarketController.Basic[index];
            bool selected = market.Selected == index && market.Confirming == null;
            HudKit.Panel(rect, new Color(1f, 1f, 1f, selected ? 0.13f : 0.07f), 8);
            if (selected) GUI.Box(rect, GUIContent.none, HudKit.RingStyle(HudKit.Orange, 8, 2));
            float x = rect.x + 14f, w = rect.width - 28f, y = rect.y + 12f;
            HudKit.Key(new Rect(rect.xMax - 36f, y, 24f, 24f), (index + 1).ToString(), false);
            string title = MarketController.Title(item);
            GUIStyle titleStyle = HudKit.Text(18, true, false, TextAnchor.MiddleLeft);
            if (HudKit.Width(title, titleStyle) > w - 30f) titleStyle = HudKit.Text(16, true, false, TextAnchor.MiddleLeft);
            HudKit.Label(new Rect(x, y, w - 30f, 24f), title, titleStyle, HudKit.Cream);
            y += 26f;
            GUIStyle detail = HudKit.Text(14, false, false, TextAnchor.UpperLeft, true);
            string text = market.Detail(item);
            float dh = HudKit.Height(text, detail, w);
            HudKit.Label(new Rect(x, y, w, dh), text, detail, HudKit.CreamDim);
            y += dh + 6f;
            DrawIcon(new Rect(x, y, w, rect.yMax - 56f - y), item);

            // El precio, que es el botón
            var price = new Rect(x, rect.yMax - 48f, w, 36f);
            MarketRefusal refusal = market.CanBuy(item);
            bool owned = refusal == MarketRefusal.Owned;
            bool can = refusal == MarketRefusal.None;
            bool hover = price.Contains(Event.current.mousePosition) || ParadorHud.Highlight == "comprar" + index;
            Color back = owned ? new Color(1f, 1f, 1f, 0.1f) : can ? (hover ? Color.Lerp(Money, Color.white, 0.18f) : Money) : new Color(0.35f, 0.18f, 0.14f, 0.7f);
            HudKit.Panel(price, back, 6);
            string label = owned ? "LO TENÉS" : refusal == MarketRefusal.Smaller ? "TENÉS UNA MÁS GRANDE"
                : refusal == MarketRefusal.NoRoom ? "NO ENTRA EN LA MOCHILA"
                : item == MarketItem.Lockpick ? $"{ParadorController.Money(market.Tuning.Price(item))} c/u" : ParadorController.Money(market.Tuning.Price(item));
            bool note = owned || refusal == MarketRefusal.Smaller || refusal == MarketRefusal.NoRoom;
            HudKit.Label(price, label, HudKit.Text(note ? 15 : 20, true, true, TextAnchor.MiddleCenter),
                can ? HudKit.Cream : HudKit.CreamDim);
            if (GUI.Button(price, GUIContent.none, GUIStyle.none))
            {
                market.Select(index);
                market.Ask(item, Event.current.control);
            }
            else if (GUI.Button(new Rect(rect.x, rect.y, rect.width, rect.height - 52f), GUIContent.none, GUIStyle.none))
            {
                market.Select(index);
            }
        }

        /// <summary>El dibujo de la tarjeta: la grilla de la mochila, o las ganzúas.</summary>
        private void DrawIcon(Rect area, MarketItem item)
        {
            if (area.height < 20f) return;
            if (item == MarketItem.Lockpick)
            {
                // Una casilla de la mochila con la ganzúa y cuántas llevás (como se ve en la grilla).
                float size = Mathf.Min(56f, area.height - 22f);
                var slot = new Rect(area.center.x - size / 2f, area.y + 2f, size, size);
                HudKit.Panel(slot, new Color(1f, 1f, 1f, 0.16f), 4);
                float cx = slot.center.x, top = slot.y + 10f;
                HudKit.Panel(new Rect(cx - 2f, top, 4f, size * 0.5f), new Color(0.78f, 0.8f, 0.82f, 0.95f), 2);
                HudKit.Panel(new Rect(cx - 6f, top + size * 0.46f, 12f, 10f), new Color(0.45f, 0.18f, 0.12f, 1f), 3);
                int have = parador.Bag.Grid.CountOf(Litoral.Simulation.Inventory.LootItem.LockpickName);
                HudKit.Label(new Rect(area.x, slot.yMax + 2f, area.width, 18f), have > 0 ? $"en la mochila: {have}" : "no tenés ninguna",
                    HudKit.Text(14, true, false, TextAnchor.MiddleCenter), have > 0 ? HudKit.Orange : HudKit.CreamDim);
                return;
            }
            MarketSystem.Size(item, market.Tuning, out int gw, out int gh);
            float cell = Mathf.Min((area.width - 10f) / gw, (area.height - 4f) / gh, 16f);
            float ox = area.center.x - gw * cell / 2f, oy = area.center.y - gh * cell / 2f;
            int nowW = parador.Bag.Grid.Width, nowH = parador.Bag.Grid.Height;
            for (int cy = 0; cy < gh; cy++)
            {
                for (int cx = 0; cx < gw; cx++)
                {
                    bool today = cx < nowW && cy < nowH;
                    var c = new Rect(ox + cx * cell + 1f, oy + cy * cell + 1f, cell - 2f, cell - 2f);
                    HudKit.Panel(c, today ? new Color(1f, 1f, 1f, 0.22f) : new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, 0.7f), 2);
                }
            }
        }

        private static void DrawLocked(Rect rect)
        {
            HudKit.Panel(rect, new Color(1f, 1f, 1f, 0.035f), 8);
            float x = rect.x + 14f, w = rect.width - 28f;
            HudKit.Label(new Rect(x, rect.y + 12f, w, 24f), "Nivel 2", HudKit.Text(18, true, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            HudKit.Label(new Rect(x, rect.y + 40f, w, 40f), "Taladro chico y más equipo", HudKit.Text(14, false, false, TextAnchor.UpperLeft, true), HudKit.CreamDim);
            var price = new Rect(x, rect.yMax - 48f, w, 36f);
            HudKit.Panel(price, new Color(1f, 1f, 1f, 0.06f), 6);
            HudKit.Label(price, "Se desbloquea más adelante", HudKit.Text(14, true, false, TextAnchor.MiddleCenter), HudKit.CreamDim);
        }

        private void DrawConfirm(Rect window, MarketItem item)
        {
            HudKit.Fill(window, new Color(0f, 0f, 0f, 0.45f));
            var rect = new Rect(window.center.x - 230f, window.center.y - 95f, 460f, 190f);
            HudKit.Frame(rect, HudKit.Orange, 10, HudKit.InkSolid);
            float x = rect.x + 24f, w = rect.width - 48f;
            HudKit.Label(new Rect(x, rect.y + 20f, w, 28f), $"¿COMPRAR {MarketController.Title(item).ToUpperInvariant()}?", HudKit.Text(22, true, true), HudKit.Orange);
            int price = market.Tuning.Price(item) * market.ConfirmingCount;
            HudKit.Label(new Rect(x, rect.y + 56f, w, 48f),
                $"{ParadorController.Money(price)} en efectivo. Te quedan {ParadorController.Money(parador.Bag.Cash - price)} encima.",
                HudKit.Text(17, false, false, TextAnchor.UpperLeft, true), HudKit.Cream);
            if (ParadorHud.Button(new Rect(x, rect.yMax - 60f, 190f, 42f), "Comprar", MarketController.UseKey.ToString(), "confirmar", true)) market.ConfirmBuy();
            if (ParadorHud.Button(new Rect(rect.xMax - 24f - 130f, rect.yMax - 60f, 130f, 42f), "No", "Esc", "no")) market.CancelConfirm();
        }
    }
}
