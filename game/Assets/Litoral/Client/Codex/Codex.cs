using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Fame;
using Litoral.Client.Heists;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Police;
using Litoral.Client.Roles;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Codex
{
    /// <summary>
    /// Códex (K): dos pestañas, EFECTOS (lo que te está pasando, con los activos primero) y CONSEJOS (cómo funciona
    /// cada cosa). Lista a la izquierda; captura y texto a la derecha. Tab cambia de pestaña. Lo no leído lleva un punto
    /// rojo. No pausa: el juego es online. La ayuda de teclas (H) sigue aparte.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class Codex : MonoBehaviour
    {
        public const KeyCode CodexKey = KeyCode.K;

        private sealed class Entry
        {
            public string Id;
            public string Title;
            public string Image;
            public string Text;
            public System.Func<bool> Active;
            public System.Func<string> Live;
            public Texture2D Loaded;
        }

        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private FameController fame;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PoliceController police;
        [SerializeField] private CustodyController custody;

        private readonly List<Entry> effects = new List<Entry>();
        private readonly List<Entry> tips = new List<Entry>();
        private readonly HashSet<string> read = new HashSet<string>();
        private bool open;
        private int tab;
        private Entry selected;

        public bool Hidden { get; set; }
        public bool IsOpen => open;

        /// <summary>Cuántas entradas falta leer (para el punto rojo de la pantalla de juego).</summary>
        public int Unread
        {
            get
            {
                int n = 0;
                foreach (Entry e in effects) if (!read.Contains(e.Id)) n++;
                foreach (Entry e in tips) if (!read.Contains(e.Id)) n++;
                return n;
            }
        }

        /// <summary>Demo grabada: el renglón que se ve con el mouse encima.</summary>
        public string DemoHover { get; set; }

        private void Awake()
        {
            foreach (string id in PlayerPrefs.GetString("codex.leidos", "").Split('|'))
                if (id.Length > 0) read.Add(id);
            Build();
        }

        // ------------------------------------------------------------------ contenido

        private void Effect(string id, string title, string image, string text, System.Func<bool> active, System.Func<string> live = null) =>
            effects.Add(new Entry { Id = "efecto." + id, Title = title, Image = image, Text = text, Active = active, Live = live });

        private void Tip(string id, string title, string image, string text) =>
            tips.Add(new Entry { Id = "consejo." + id, Title = title, Image = image, Text = text });

        private bool Robber => roles != null && roles.Role != null && roles.Role.IsRobber;
        private bool InCity => monitor != null && monitor.InCity;
        private int FameLevel => fame != null && fame.State != null ? fame.State.Level : 1;
        private int Percent(float factor) => Mathf.RoundToInt((factor - 1f) * 100f);

        private void Build()
        {
            Effect("vecino", "Vecino", "vecino",
                "Andás a cara descubierta por la Ciudad. Nadie te persigue, podés abrir la cuenta del banco y revisar " +
                "contenedores. No podés robar ni venderle al reducidor.",
                () => InCity && !Robber);
            Effect("ladron", "Ladrón", "ladron",
                "Tenés puesto el pasamontañas. Podés robar y venderle al reducidor, pero la policía te persigue si te ve. " +
                "Al salir de la Ciudad por el Paso dejás de serlo.",
                () => Robber);
            Effect("solo", "Modo solo", "solo",
                "Jugás sin banda: arrancás con más fama (nivel 4) para que los golpes rindan desde el principio.",
                () => fame != null && fame.State != null && fame.State.Solo);
            Effect("fama", "Fama", "fama",
                "Sube mientras andás de ladrón por la Ciudad y cada vez que un golpe sale bien. Con más fama, el reducidor " +
                "paga más y aparecen cosas extra al abrir muebles; también salen más patrullas.",
                () => fame != null && fame.State != null, () => $"Fama {FameLevel}");
            Effect("venta", "Venta", "venta",
                "Lo que el reducidor te paga de más por tu fama: +0, 10, 20, 35 o 50 %.",
                () => fame != null && fame.State != null && fame.PriceFactor > 1.001f, () => $"Venta +{Percent(fame.PriceFactor)} %");
            Effect("botin", "Botín extra", "botin",
                "La chance de encontrar un objeto de más al abrir un mueble: +0, 10, 20, 35 o 50 % según tu fama.",
                () => fame != null && fame.State != null && fame.ExtraLootChance > 0.001f, () => $"Botín extra +{Mathf.RoundToInt(fame.ExtraLootChance * 100f)} %");
            Effect("alarma", "Alarma sonando", "alarma",
                "Rompiste o forzaste algo y la alarma cuenta para atrás. Si llega a cero, el golpe queda denunciado.",
                () => heist != null && heist.State != null && heist.State.Outcome == HeistOutcome.InProgress && heist.State.Alarm == AlarmState.Countdown);
            Effect("denunciado", "Denunciado", "denunciado",
                "Alguien avisó: la policía va al local y la tarjeta del golpe muestra cuánto falta. Salí antes de que llegue.",
                () => heist != null && heist.State != null && heist.State.Outcome == HeistOutcome.InProgress && heist.State.Police != PoliceState.None);
            Effect("cerco", "Cerco en el Paso", "cerco",
                "Después de una denuncia, un policía corta el Paso un rato. El golpe cuenta recién cuando cruzás el Paso con " +
                "vida o le vendés al reducidor. Pasalo agachado y sin que te vea, o esperá que se levante.",
                () => police != null && police.Force != null && police.Force.BlockadeActive,
                () => "Cerco · " + Clock(police.Force.BlockadeTimer));
            Effect("persecucion", "Te persigue la policía", "persecucion",
                "Un policía te vio. Cortá la línea de vista: doblá una esquina, metete en algún lado o agachate.",
                () => police != null && police.Force != null && police.Force.AnyChasing);
            Effect("buscan", "Te buscan", "buscan",
                "Te perdieron de vista y te buscan donde te vieron por última vez. Alejate sin que te vean.",
                () => police != null && police.Force != null && police.Force.Hunting && !police.Force.AnyChasing);
            Effect("manos", "Manos arriba", "manos",
                "Te rendiste: no te dañan y te pueden esposar. Mantené X para bajar las manos y salir corriendo.",
                () => custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered);
            Effect("esposado", "Esposado", "esposado",
                "Te agarraron: perdés lo que llevabas encima (la mochila y el efectivo). La cuenta del banco no se toca.",
                () => custody != null && custody.State != null && custody.State.InReport);

            Tip("paso", "El Paso", "paso",
                "El Puente es la única salida de la Ciudad. Al cruzarlo hacia el Cordón dejás de ser ladrón y el golpe que " +
                "tenías encima cuenta como cumplido.");
            Tip("pasamontanas", "El pasamontañas", "pasamontanas",
                "Mantené P quieto para ponértelo o sacártelo. Con él puesto sos ladrón: podés robar, y te pueden perseguir.");
            Tip("golpes", "Golpes y alarmas", "golpes",
                "Entrá, controlá a la gente apuntándole, abrí la caja y los muebles y salí. Romper cosas dispara la alarma; " +
                "si un cliente se escapa o un empleado aprieta el botón, el golpe queda denunciado.");
            Tip("mochila", "La mochila", "mochila",
                "Tab la abre. Arrastrá para acomodar, R gira, doble clic pasa al otro lado y con G apretada pasás todo lo " +
                "que tocás con el mouse. Clic derecho abre los paquetes.");
            Tip("reducidor", "El reducidor", "reducidor",
                "Atiende en un furgón y se muda cada tanto: buscalo en el mapa. Compra lo robado solo a ladrones y paga más " +
                "con más fama. La plata la deja sobre la mesa: juntala con E. Si no te entra en la mochila, lo que sobra queda " +
                "en la mesa hasta que hagas lugar. La plata no se le vende.");
            Tip("fama", "La fama", "famatip",
                "Va del 1 al 5 y se gana solo siendo ladrón. Sube andando de ladrón y con cada golpe que sale bien. Mejora la venta y el botín extra, " +
                "pero también salen más patrullas.");
            Tip("policia", "La policía", "policia",
                "Las patrullas caminan las calles. Si te ven con el pasamontañas, te persiguen y piden refuerzos. Agachado " +
                "te ven desde menos lejos.");
            Tip("rendirse", "Rendirse", "rendirse",
                "Mantené X para levantar las manos. Así no te lastiman; si te esposan perdés lo que llevás en la mochila pero " +
                "conservás el equipo (la mochila comprada). Si te agarran sin rendirte, perdés todo, equipo incluido.");
            Tip("banco", "El banco", "banco",
                "Como vecino, en la ventanilla del Banco Ribereño: E, confirmás con E y pagás $ 5.000. La cuenta arranca en " +
                "$ 0 y se carga lavando la plata sucia; el cajero te da efectivo de la cuenta.");
            Tip("basura", "La basura", "basura",
                "Los contenedores verdes los revisa cualquiera, sin alarma: E y cada lugar se destapa de a uno. Sale basura " +
                "(de a $ 10), efectivo, anillos, paquetes para abrir y, muy de vez en cuando, algo legendario. Se vuelven a " +
                "llenar a los 10 minutos.");
            Tip("plata", "La plata", "plata",
                "El efectivo es un objeto de la mochila: cada casilla junta hasta $ 25.000 y pasado eso abre otra. Si no hay " +
                "lugar, no se agarra: queda en el mueble, en el contenedor o en la mesa del reducidor, y el cajero y el escondite " +
                "no te dan más de lo que entra. Al pagar se usan primero las pilas más chicas. Si te agarran, se pierde con la mochila.");
            Tip("ruleta", "La ruleta", "ruleta",
                "En la timba del Parador se juega solo con fichas. Junto a la mesa, la rueda elige Jugar o Cambiar. Cambiar compra " +
                "fichas con el efectivo encima o las vende, 1 a 1. Las fichas van a la mochila (100 por casilla). Jugando: clic pone, " +
                "clic derecho saca, X saca todo y Tab va al cambio. Cada tirada dura 43 s (20 de apuestas) y paga en fichas; " +
                "tope de $ 200.000 por lugar. El reducidor paga $ 10 por ficha: cambialas en la mesa.");
            Tip("mapa", "El mapa", "mapa",
                "M abre el mapa grande. Buscá un lugar en la lista, mirá su ficha y tocá «Llevame»: el GPS marca la ruta en " +
                "violeta, también en el minimapa. Clic derecho marca cualquier punto; Supr borra la ruta.");
        }

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ teclado

        private void Update()
        {
            if (Hidden) return;
            if (Input.GetKeyDown(CodexKey))
            {
                if (open) Close();
                else if (keyboard.Active && !ModalUi.Open) Open(0);
            }
            else if (open && Input.GetKeyDown(KeyCode.Escape)) Close();
            else if (open && Input.GetKeyDown(KeyCode.Tab)) SetTab(1 - tab);
            else if (open && (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow)))
            {
                List<Entry> list = Ordered();
                int i = list.IndexOf(selected);
                i = Mathf.Clamp(i + (Input.GetKeyDown(KeyCode.DownArrow) ? 1 : -1), 0, list.Count - 1);
                Select(list[i]);
            }
        }

        public void Open(int whichTab)
        {
            open = true;
            ModalUi.Overlay = true;
            SetTab(whichTab);
        }

        public void Close()
        {
            open = false;
            ModalUi.Overlay = false;
            DemoHover = null;
        }

        private void OnDisable()
        {
            if (open) ModalUi.Overlay = false;
        }

        public void SetTab(int which)
        {
            tab = which;
            List<Entry> list = Ordered();
            Select(list.Count > 0 ? list[0] : null);
        }

        /// <summary>Demo grabada: selecciona la entrada con ese título.</summary>
        public void DemoSelect(string title)
        {
            Entry e = Ordered().Find(x => x.Title == title);
            if (e != null) Select(e);
        }

        private void Select(Entry entry)
        {
            selected = entry;
            if (entry == null || !read.Add(entry.Id)) return;
            PlayerPrefs.SetString("codex.leidos", string.Join("|", read));
            PlayerPrefs.Save();
        }

        /// <summary>La pestaña actual; en EFECTOS, los activos primero.</summary>
        private List<Entry> Ordered()
        {
            if (tab == 1) return tips;
            var list = new List<Entry>(effects);
            list.Sort((a, b) => IsActive(b).CompareTo(IsActive(a)));
            return list;
        }

        private static bool IsActive(Entry e)
        {
            try { return e.Active != null && e.Active(); }
            catch (System.NullReferenceException) { return false; }
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (Hidden) return;
            if (!open)
            {
                DrawHint();
                return;
            }
            GUI.depth = -5;
            HudKit.Begin();
            HudKit.Fill(new Rect(0, 0, HudKit.W, HudKit.H), new Color(0.04f, 0.04f, 0.06f, 0.82f));
            float width = Mathf.Min(1240f, HudKit.W - 80f);
            var frame = new Rect((HudKit.W - width) / 2f, 50f, width, HudKit.H - 110f);
            HudKit.Panel(frame, new Color32(30, 28, 36, 250), 14);

            // Pestañas
            HudKit.Label(new Rect(frame.x + 28f, frame.y + 20f, 200f, 30f), "CÓDEX", HudKit.Text(24, true), HudKit.Cream);
            float tx = frame.x + 160f;
            string[] names = { "EFECTOS", "CONSEJOS" };
            for (int i = 0; i < 2; i++)
            {
                var chip = new Rect(tx, frame.y + 18f, 140f, 34f);
                HudKit.Panel(chip, tab == i ? HudKit.Orange : new Color32(255, 255, 255, 18), 17);
                HudKit.Label(chip, names[i], HudKit.Text(14, true, true, TextAnchor.MiddleCenter), tab == i ? HudKit.Dark : HudKit.Cream);
                if (UnreadIn(i == 0 ? effects : tips) > 0) HudKit.Panel(new Rect(chip.xMax - 12f, chip.y - 2f, 12f, 12f), HudKit.Red, 6);
                Event e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0 && chip.Contains(e.mousePosition))
                {
                    SetTab(i);
                    e.Use();
                }
                tx += 150f;
            }
            HudKit.Label(new Rect(frame.xMax - 340f, frame.y + 28f, 310f, 18f), "Tab cambia · K o Esc cierra · el juego sigue",
                HudKit.Text(12, false, true, TextAnchor.UpperRight), HudKit.CreamDim);

            // Lista
            List<Entry> list = Ordered();
            var listRect = new Rect(frame.x + 20f, frame.y + 70f, 330f, frame.height - 90f);
            float y = listRect.y;
            bool shownActiveHeader = false, shownRestHeader = false;
            foreach (Entry entry in list)
            {
                bool active = tab == 0 && IsActive(entry);
                if (tab == 0 && active && !shownActiveHeader)
                {
                    HudKit.Label(new Rect(listRect.x + 8f, y, 200f, 16f), "ACTIVOS", HudKit.Text(12, true, true), HudKit.Green);
                    y += 20f;
                    shownActiveHeader = true;
                }
                if (tab == 0 && !active && !shownRestHeader)
                {
                    HudKit.Label(new Rect(listRect.x + 8f, y + 4f, 200f, 16f), "OTROS", HudKit.Text(12, true, true), HudKit.CreamDim);
                    y += 24f;
                    shownRestHeader = true;
                }
                var row = new Rect(listRect.x, y, listRect.width, 34f);
                bool hot = row.Contains(Event.current.mousePosition) || DemoHover == entry.Title;
                if (entry == selected) HudKit.Panel(row, new Color32(255, 255, 255, 34), 8);
                else if (hot) HudKit.Panel(row, new Color32(255, 255, 255, 16), 8);
                if (active) HudKit.Panel(new Rect(row.x + 10f, row.y + 12f, 10f, 10f), HudKit.Green, 5);
                string title = entry.Live != null && active ? entry.Live() : entry.Title;
                HudKit.Label(new Rect(row.x + 28f, row.y + 7f, row.width - 60f, 20f), title, HudKit.Text(15, entry == selected || active), active || tab == 1 ? HudKit.Cream : HudKit.CreamDim);
                if (!read.Contains(entry.Id)) HudKit.Panel(new Rect(row.xMax - 20f, row.y + 12f, 10f, 10f), HudKit.Red, 5);
                Event e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0 && row.Contains(e.mousePosition))
                {
                    Select(entry);
                    e.Use();
                }
                y += 36f;
            }

            // Detalle
            if (selected == null) return;
            var detail = new Rect(listRect.xMax + 24f, frame.y + 70f, frame.xMax - listRect.xMax - 48f, frame.height - 90f);
            if (selected.Loaded == null && selected.Image != null) selected.Loaded = Resources.Load<Texture2D>("Codex/" + selected.Image);
            float imageHeight = 0f;
            if (selected.Loaded != null)
            {
                imageHeight = Mathf.Min(detail.width * selected.Loaded.height / selected.Loaded.width, detail.height * 0.62f);
                float imageWidth = imageHeight * selected.Loaded.width / selected.Loaded.height;
                GUI.DrawTexture(new Rect(detail.x, detail.y, imageWidth, imageHeight), selected.Loaded, ScaleMode.ScaleToFit);
            }
            float ty = detail.y + imageHeight + 18f;
            bool on = tab == 0 && IsActive(selected);
            HudKit.Label(new Rect(detail.x, ty, detail.width, 30f), selected.Live != null && on ? selected.Live() : selected.Title, HudKit.Text(24, true), HudKit.Cream);
            if (on)
            {
                float w = HudKit.Width(selected.Live != null ? selected.Live() : selected.Title, HudKit.Text(24, true));
                var badge = new Rect(detail.x + w + 14f, ty + 4f, 70f, 22f);
                HudKit.Panel(badge, HudKit.GoodBack, 11);
                HudKit.Label(badge, "ACTIVO", HudKit.Text(11, true, true, TextAnchor.MiddleCenter), HudKit.Green);
            }
            ty += 40f;
            GUIStyle body = HudKit.Text(16, false, false, TextAnchor.UpperLeft, true);
            HudKit.Label(new Rect(detail.x, ty, detail.width, HudKit.Height(selected.Text, body, detail.width) + 6f), selected.Text, body, HudKit.CreamDim);
        }

        private int UnreadIn(List<Entry> list)
        {
            int n = 0;
            foreach (Entry e in list) if (!read.Contains(e.Id)) n++;
            return n;
        }

        /// <summary>Abajo al centro, chiquito: "K códex" (con punto rojo si hay algo sin leer).</summary>
        private void DrawHint()
        {
            if (ModalUi.Open || Cursor.lockState != CursorLockMode.Locked) return;
            HudKit.Begin();
            // Al lado de la fila de rol y fama (la dibuja la pantalla de juego).
            Rect row = Litoral.Client.Interface.GameHud.StatusRow;
            var rect = row.width > 0f ? new Rect(row.xMax + 12f, row.y + 6f, 90f, 22f) : new Rect(HudKit.W / 2f + 150f, HudKit.H - 50f, 90f, 22f);
            HudKit.Key(new Rect(rect.x, rect.y, 22f, 22f), "K", true);
            HudKit.Shadowed(new Rect(rect.x + 28f, rect.y + 1f, 70f, 20f), "códex", HudKit.Text(16, true, true), HudKit.CreamDim);
            if (Unread > 0) HudKit.Panel(new Rect(rect.x + 16f, rect.y - 5f, 10f, 10f), HudKit.Red, 5);
        }
    }
}
