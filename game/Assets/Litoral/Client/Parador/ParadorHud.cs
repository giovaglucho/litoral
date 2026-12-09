using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// Lo que se ve del Parador (H3.2): el menú junto a Cacho, sus dos ventanas (lavar y escondite), el "¿A dónde vas?" de la
    /// ruta y de la punta del Puente, y la pantalla de carga del viaje. Las ventanas se usan con el teclado o el mouse.
    /// </summary>
    public sealed class ParadorHud : MonoBehaviour
    {
        private const float WindowWidth = 560f;

        [SerializeField] private ParadorController parador;

        private Camera view;

        public bool Hidden { get; set; }

        /// <summary>Opción que la demo muestra como si el mouse estuviera encima.</summary>
        public static string Highlight { get; set; }

        private void OnGUI()
        {
            if (Hidden || parador.Tuning == null) return;
            if (view == null) view = Camera.main;
            GUI.depth = -10; // encima de la pantalla de juego
            HudKit.Begin();
            if (parador.Travel.Active)
            {
                DrawLoading();
                return;
            }
            if (parador.Open != ParadorController.Window.None)
            {
                DrawWindow();
                return;
            }
            if (ModalUi.Open) return;
            if (parador.NearCacho) DrawCachoMenu();
            else if (parador.OfferTravel) DrawTravelChooser();
        }

        // ------------------------------------------------------------------ menú junto a Cacho

        private void DrawCachoMenu()
        {
            if (view == null) return;
            Vector3 screen = view.WorldToScreenPoint(parador.CachoPosition + Vector3.up * 1.4f);
            if (screen.z <= 0f) return;
            bool account = parador.BankState.Account.IsOpen;
            Rect rect = ObjectMenu.Open(screen, "Cacho · el dueño", 3, account ? 0 : 1);
            float y = ObjectMenu.FirstRow(rect);
            y = ObjectMenu.Row(rect, y, ParadorController.TalkKey.ToString(), false, "Hablar", "qué hay para hacer", true);
            int percent = Mathf.RoundToInt(parador.Tuning.LaunderCommission * 100f);
            y = ObjectMenu.Row(rect, y, ParadorController.LaunderKey.ToString(), true, "Lavar plata",
                account ? $"al instante · se queda el {percent} %" : "sin cuenta en el banco (se abre como vecino)", account);
            ObjectMenu.Row(rect, y, ParadorController.StashKey.ToString(), false, "Escondite",
                $"solo plata · {ParadorController.Money(parador.Stash.Amount)} de {ParadorController.Money(parador.Stash.Capacity)}", true);
        }

        // ------------------------------------------------------------------ ventanas

        private void DrawWindow()
        {
            if (parador.Open == ParadorController.Window.Talk)
            {
                DrawTalk();
                return;
            }
            bool launder = parador.Open == ParadorController.Window.Launder;
            float height = launder ? 400f : 380f;
            var rect = new Rect((HudKit.W - WindowWidth) / 2f, (HudKit.H - height) / 2f, WindowWidth, height);
            HudKit.Frame(rect, HudKit.Orange, 12, HudKit.InkSolid);
            float x = rect.x + 28f, inner = WindowWidth - 56f, y = rect.y + 22f;
            GUIStyle title = HudKit.Text(24, true, true);
            GUIStyle body = HudKit.Text(17, false, false, TextAnchor.UpperLeft, true);
            GUIStyle strong = HudKit.Text(18, true, false, TextAnchor.MiddleLeft);
            GUIStyle small = HudKit.Text(15, false, false, TextAnchor.MiddleLeft);
            HudKit.Label(new Rect(x, y, inner, 30f), launder ? "LAVAR CON CACHO" : "EL ESCONDITE DE CACHO", title, HudKit.Orange);
            y += 38f;
            string intro = launder
                ? "La plata sucia pasa a tu cuenta del Banco Ribereño al instante. Cacho se queda su parte."
                : "Guarda solo plata. Lo que está acá no se pierde si caés preso.";
            float h = HudKit.Height(intro, body, inner);
            HudKit.Label(new Rect(x, y, inner, h), intro, body, HudKit.CreamDim);
            y += h + 14f;

            // Lo que hay
            Pair(x, y, inner, "Efectivo encima", ParadorController.Money(parador.Bag.Cash), small, strong);
            y += 28f;
            if (launder)
                Pair(x, y, inner, "En la cuenta del banco", parador.BankState.Account.IsOpen ? ParadorController.Money(parador.BankState.Account.Balance) : "sin cuenta", small, strong);
            else
                Pair(x, y, inner, "En el escondite", $"{ParadorController.Money(parador.Stash.Amount)} de {ParadorController.Money(parador.Stash.Capacity)}", small, strong);
            y += 40f;

            // El monto: − $ 10.000 +  [Todo]
            const float button = 44f;
            if (Button(new Rect(x, y, button, button), "−", null, "menos")) parador.SetAmount(parador.Amount - parador.AmountStep);
            var amountRect = new Rect(x + button + 10f, y, 220f, button);
            HudKit.Panel(amountRect, HudKit.Card, 8);
            HudKit.Label(amountRect, ParadorController.Money(parador.Amount), HudKit.Text(24, true, true, TextAnchor.MiddleCenter), HudKit.Cream);
            if (Button(new Rect(amountRect.xMax + 10f, y, button, button), "+", null, "mas")) parador.SetAmount(parador.Amount + parador.AmountStep);
            if (Button(new Rect(amountRect.xMax + 64f, y, 110f, button), "Todo", ParadorController.AllKey.ToString(), "todo")) parador.SetAmount(parador.MaxAmount);
            y += button + 8f;
            HudKit.Label(new Rect(x, y, inner, 18f), "Flechas ← → de a $ 1.000 · ↑ ↓ de a $ 10.000", HudKit.Text(13, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
            y += 26f;

            if (launder)
            {
                int fee = ParadorSystem.Commission(parador.Amount, parador.Tuning);
                HudKit.Label(new Rect(x, y, inner, 22f),
                    $"Cacho se queda {ParadorController.Money(fee)} · a la cuenta van {ParadorController.Money(parador.Amount - fee)}",
                    HudKit.Text(17, true, false, TextAnchor.MiddleLeft), HudKit.Cream);
                y += 32f;
            }

            // Lo que pasó con la última operación
            if (!string.IsNullOrEmpty(parador.Feedback))
            {
                float fh = HudKit.Height(parador.Feedback, body, inner);
                HudKit.Label(new Rect(x, y, inner, fh), parador.Feedback, body, parador.FeedbackGood ? HudKit.Green : HudKit.Red);
            }

            // Botones de abajo
            float by = rect.yMax - 62f;
            float bx = x;
            if (launder)
            {
                if (Button(new Rect(bx, by, 170f, 42f), "Lavar", ParadorController.LaunderKey.ToString(), "lavar", true)) parador.Launder();
                bx += 180f;
            }
            else
            {
                if (Button(new Rect(bx, by, 170f, 42f), "Guardar", ParadorController.LaunderKey.ToString(), "guardar", true)) parador.Deposit();
                bx += 180f;
                if (Button(new Rect(bx, by, 150f, 42f), "Sacar", ParadorController.StashKey.ToString(), "sacar")) parador.Withdraw();
                bx += 160f;
            }
            if (Button(new Rect(rect.xMax - 28f - 130f, by, 130f, 42f), "Cerrar", "Esc", "cerrar")) parador.CloseWindow();
        }

        /// <summary>La charla con Cacho: lo que dice y "Dale".</summary>
        private void DrawTalk()
        {
            GUIStyle body = HudKit.Text(19, false, false, TextAnchor.UpperLeft, true);
            float inner = WindowWidth + 40f - 56f;
            string text = parador.Talk ?? "";
            float textHeight = HudKit.Height(text, body, inner);
            float height = 22f + 34f + 12f + textHeight + 24f + 42f + 22f;
            var rect = new Rect((HudKit.W - WindowWidth - 40f) / 2f, HudKit.H * 0.76f - height / 2f, WindowWidth + 40f, height);
            HudKit.Frame(rect, HudKit.Orange, 12, HudKit.InkSolid);
            float x = rect.x + 28f, y = rect.y + 22f;
            HudKit.Label(new Rect(x, y, inner, 30f), "CACHO", HudKit.Text(24, true, true), HudKit.Orange);
            HudKit.Label(new Rect(x + 96f, y + 4f, inner - 96f, 26f), "el dueño del Parador", HudKit.Text(16, false, true, TextAnchor.MiddleLeft), HudKit.CreamDim);
            y += 46f;
            HudKit.Label(new Rect(x, y, inner, textHeight), text, body, HudKit.Cream);
            if (Button(new Rect(rect.xMax - 28f - 150f, rect.yMax - 62f, 150f, 42f), "Dale", ParadorController.LaunderKey.ToString(), "dale", true))
                parador.CloseWindow();
        }

        private static void Pair(float x, float y, float width, string label, string value, GUIStyle small, GUIStyle strong)
        {
            HudKit.Label(new Rect(x, y, width, 24f), label, small, HudKit.CreamDim);
            HudKit.Label(new Rect(x + 230f, y, width - 230f, 24f), value, strong, HudKit.Cream);
        }

        /// <summary>Un botón con su tecla: se aprieta con el mouse (la tecla la lee el controlador).</summary>
        internal static bool Button(Rect rect, string label, string key, string id, bool main = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition) || Highlight == id;
            Color back = main ? new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, hover ? 0.55f : 0.32f)
                : new Color(1f, 1f, 1f, hover ? 0.18f : 0.08f);
            HudKit.Panel(rect, back, 8);
            GUIStyle style = HudKit.Text(18, true, false, TextAnchor.MiddleCenter);
            if (key != null)
            {
                float keyWidth = Mathf.Max(26f, HudKit.Width(key, HudKit.Text(14, true, true)) + 12f);
                float labelWidth = HudKit.Width(label, style);
                float start = rect.x + (rect.width - keyWidth - 8f - labelWidth) / 2f;
                HudKit.Key(new Rect(start, rect.y + (rect.height - 26f) / 2f, keyWidth, 26f), key, main);
                HudKit.Label(new Rect(start + keyWidth + 8f, rect.y, labelWidth + 4f, rect.height), label, style, HudKit.Cream);
            }
            else
            {
                HudKit.Label(rect, label, HudKit.Text(24, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        // ------------------------------------------------------------------ ¿a dónde vas?

        private void DrawTravelChooser()
        {
            bool toCity = parador.OfferDestination == TravelDestination.Ciudad;
            int rows = toCity ? 1 : 2;
            float height = 56f + rows * 40f + (toCity ? 0f : 22f) + 30f;
            var rect = new Rect((HudKit.W - 440f) / 2f, HudKit.H - 140f - height, 440f, height);
            HudKit.Frame(rect, HudKit.Orange, 10, HudKit.InkSolid);
            HudKit.Label(new Rect(rect.x + 20f, rect.y + 14f, 400f, 24f), "¿A DÓNDE VAS?", HudKit.Text(20, true, true), HudKit.Orange);
            float y = rect.y + 50f;
            GUIStyle name = HudKit.Text(18, true, false, TextAnchor.MiddleLeft);
            GUIStyle detail = HudKit.Text(15, false, false, TextAnchor.MiddleLeft);
            if (toCity)
            {
                Option(rect.x + 20f, y, "1", "La Ciudad", "a la punta del Puente", true, name, detail);
            }
            else
            {
                Option(rect.x + 20f, y, "1", "El Parador", "refugio sobre la ruta · zona segura", true, name, detail);
                Option(rect.x + 20f, y + 40f, "2", "Tu casa", "llega con la base", false, name, detail);
            }
            HudKit.Label(new Rect(rect.x + 20f, rect.yMax - 32f, 400f, 20f),
                toCity ? "Estás en la ruta, frente al arco." : "O seguí caminando: el Puente lleva a la Ciudad.",
                HudKit.Text(14, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
        }

        private static void Option(float x, float y, string key, string label, string detail, bool enabled, GUIStyle name, GUIStyle small)
        {
            HudKit.Key(new Rect(x, y + 3f, 26f, 26f), key, enabled);
            float w = HudKit.Width(label, name);
            HudKit.Label(new Rect(x + 38f, y, w + 4f, 32f), label, name, enabled ? HudKit.Cream : HudKit.CreamDim);
            HudKit.Label(new Rect(x + 50f + w, y, 300f, 32f), detail, small, HudKit.CreamDim);
        }

        // ------------------------------------------------------------------ carga del viaje

        private void DrawLoading()
        {
            TravelState travel = parador.Travel;
            float p = travel.Progress;
            // Se tapa rápido, se mantiene y se destapa al final (el jugador se mueve a la mitad, tapado).
            float alpha = Mathf.Clamp01(Mathf.Min(p / 0.18f, (1f - p) / 0.18f));
            var full = new Rect(0f, 0f, HudKit.W, HudKit.H);
            HudKit.Fill(full, new Color(0.06f, 0.055f, 0.07f, alpha));
            if (alpha < 0.6f) return;
            bool toParador = travel.Destination == TravelDestination.Parador;
            Color text = new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, alpha);
            Color dim = new Color(HudKit.Cream.r, HudKit.Cream.g, HudKit.Cream.b, alpha * 0.6f);
            float cy = HudKit.H / 2f;
            HudKit.Label(new Rect(0f, cy - 70f, HudKit.W, 22f), toParador ? "SALIENDO POR LA RUTA" : "VOLVIENDO POR LA RUTA",
                HudKit.Text(16, true, true, TextAnchor.MiddleCenter), new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, alpha));
            HudKit.Label(new Rect(0f, cy - 44f, HudKit.W, 56f), toParador ? "EL PARADOR" : "LA CIUDAD",
                HudKit.Text(48, true, true, TextAnchor.MiddleCenter), text);
            HudKit.Label(new Rect(0f, cy + 14f, HudKit.W, 24f),
                toParador ? "Refugio sobre la ruta del Cordón · zona segura" : "Llegás a la punta del Puente, del lado del Cordón",
                HudKit.Text(18, false, false, TextAnchor.MiddleCenter), dim);
            HudKit.Bar(new Rect(HudKit.W / 2f - 160f, cy + 56f, 320f, 6f), p, HudKit.Orange, new Color(1f, 1f, 1f, 0.15f * alpha));
        }
    }
}
