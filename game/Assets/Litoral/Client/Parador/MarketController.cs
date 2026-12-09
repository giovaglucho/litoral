using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// H3.2 parte B: el mercado negro, en la computadora vieja del Parador o desde el menú de Cacho. Pestaña Equipo (sección
    /// Básico: mochila mediana, bolso grande y ganzúa); Vehículos y Construcción se ven en gris con el motivo. Se paga con el
    /// efectivo encima. Clic (o E) pide confirmar; Ctrl + clic compra directo (la ganzúa, de a varias). Las mochilas son
    /// equipo; la ganzúa es un objeto de un solo uso que va a la mochila. Las reglas están en <see cref="MarketSystem"/>.
    /// </summary>
    public sealed class MarketController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;

        public enum Tab { Equipment, Vehicles, Building }

        public static readonly MarketItem[] Basic = { MarketItem.MediumBag, MarketItem.BigBag, MarketItem.Lockpick };

        [SerializeField] private ParadorController parador;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [Tooltip("Dónde se para el que usa la computadora (marca Parador_Computadora)")]
        [SerializeField] private Transform computer;

        private bool atCacho;
        private int openedFrame = -1;

        public MarketTuning Tuning { get; private set; }
        public bool IsOpen { get; private set; }
        public bool Near { get; private set; }
        public Tab Current { get; private set; }
        public int Selected { get; private set; }
        /// <summary>Lo que espera la confirmación ("¿Comprar…?"), o null.</summary>
        public MarketItem? Confirming { get; private set; }
        /// <summary>Cuántos se confirman (la ganzúa con Ctrl, de a varias).</summary>
        public int ConfirmingCount { get; private set; } = 1;
        public string Feedback { get; private set; }
        public bool FeedbackGood { get; private set; }

        public Vector3 ComputerPosition => computer.position;

        private void Awake()
        {
            Tuning = parador.Settings.ToMarketTuning();
        }

        private void Update()
        {
            Near = parador.InParador && Flat(player.transform.position - computer.position) <= parador.Tuning.InteractDistance;
            if (IsOpen)
            {
                bool there = atCacho ? parador.NearCacho : Near;
                if (!there || !parador.CanUse) Close();
                else if (Time.frameCount != openedFrame) UpdateWindow(); // la E que la abrió no compra
            }
            else if (Near && parador.CanUse && keyboard.Active && !ModalUi.Open && Input.GetKeyDown(UseKey))
            {
                Open();
            }
        }

        /// <summary>Abre el mercado: en la computadora o desde el menú de Cacho (la misma pantalla, como en el género).</summary>
        public void Open(bool atCacho = false)
        {
            this.atCacho = atCacho;
            openedFrame = Time.frameCount;
            IsOpen = true;
            ModalUi.Panel = true;
            Current = Tab.Equipment;
            Confirming = null;
            Feedback = null;
            parador.Click();
        }

        public void Close()
        {
            IsOpen = false;
            Confirming = null;
            Feedback = null;
        }

        private void UpdateWindow()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Confirming != null) Confirming = null;
                else Close();
                return;
            }
            if (Confirming != null)
            {
                if (Input.GetKeyDown(UseKey) || Input.GetKeyDown(KeyCode.Return)) ConfirmBuy();
                return;
            }
            if (Current != Tab.Equipment) return;
            for (int i = 0; i < Basic.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) Selected = i;
            }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) Selected = (Selected + Basic.Length - 1) % Basic.Length;
            if (Input.GetKeyDown(KeyCode.RightArrow)) Selected = (Selected + 1) % Basic.Length;
            if (Input.GetKeyDown(UseKey) || Input.GetKeyDown(KeyCode.Return)) Ask(Basic[Selected], quick: false);
        }

        public void SetTab(Tab tab)
        {
            if (tab == Tab.Equipment) Current = tab;
            else Tell(tab == Tab.Vehicles ? "Vehículos: llega con los autos." : "Construcción: llega con la base.", false);
        }

        public void Select(int index) => Selected = Mathf.Clamp(index, 0, Basic.Length - 1);

        /// <summary>Clic en el precio: pide confirmar (o compra directo con Ctrl; la ganzúa, de a varias).</summary>
        public void Ask(MarketItem item, bool quick)
        {
            Selected = System.Array.IndexOf(Basic, item);
            int count = 1;
            if (item == MarketItem.Lockpick && quick) count = Mathf.Max(1, MarketSystem.Affordable(parador.Bag, Tuning, Tuning.LockpickBulk));
            MarketRefusal refusal = MarketSystem.CanBuy(item, parador.Bag, Tuning, count);
            if (refusal != MarketRefusal.None)
            {
                Tell(RefusalText(item, refusal), false);
                return;
            }
            Feedback = null;
            if (quick) Buy(item, count);
            else
            {
                Confirming = item;
                ConfirmingCount = 1;
            }
        }

        public void ConfirmBuy()
        {
            if (Confirming == null) return;
            MarketItem item = Confirming.Value;
            Confirming = null;
            Buy(item, ConfirmingCount);
        }

        public void CancelConfirm() => Confirming = null;

        private void Buy(MarketItem item, int count)
        {
            MarketRefusal refusal = MarketSystem.Buy(item, parador.Bag, Tuning, count);
            if (refusal != MarketRefusal.None)
            {
                Tell(RefusalText(item, refusal), false);
                return;
            }
            parador.Click();
            if (item == MarketItem.Lockpick)
            {
                int have = parador.Bag.Grid.CountOf(Litoral.Simulation.Inventory.LootItem.LockpickName);
                string bought = count == 1 ? "una ganzúa" : $"{count} ganzúas";
                Tell($"Compraste {bought} por {ParadorController.Money(Tuning.LockpickPrice * count)}: están en la mochila (tenés {have}). " +
                     "Cada puerta o caja que abrís sin romper gasta una.", true);
            }
            else
            {
                Tell($"Compraste {Name(item)}: ahora tenés {parador.Bag.Grid.Width} × {parador.Bag.Grid.Height} lugares. Lo que llevabas pasó a la nueva.", true);
            }
            Debug.Log($"[Litoral] Mercado negro: compró {count} {item} por {Tuning.Price(item) * count}; mochila {parador.Bag.Grid.Width}x{parador.Bag.Grid.Height}");
        }

        public bool Owns(MarketItem item) => MarketSystem.Owns(item, parador.Bag, Tuning);

        public MarketRefusal CanBuy(MarketItem item) => MarketSystem.CanBuy(item, parador.Bag, Tuning);

        public string RefusalText(MarketItem item, MarketRefusal refusal)
        {
            switch (refusal)
            {
                case MarketRefusal.NoCash: return $"No te alcanza: {Name(item)} sale {ParadorController.Money(Tuning.Price(item))} en efectivo y tenés {ParadorController.Money(parador.Bag.Cash)} encima.";
                case MarketRefusal.Owned: return "Ya lo tenés.";
                case MarketRefusal.Smaller: return "Ya tenés una mochila más grande.";
                case MarketRefusal.NoRoom: return "No entra en la mochila: hacé lugar (Tab) y volvé.";
                default: return "";
            }
        }

        public static string Name(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return "la mochila mediana";
                case MarketItem.BigBag: return "el bolso grande";
                default: return "la ganzúa";
            }
        }

        public static string Title(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return "Mochila mediana";
                case MarketItem.BigBag: return "Bolso grande";
                default: return "Ganzúa";
            }
        }

        public string Detail(MarketItem item)
        {
            if (item == MarketItem.Lockpick)
                return $"Abre una puerta o una caja sin ruido. De un solo uso; va a la mochila (Ctrl + clic: {Tuning.LockpickBulk})";
            MarketSystem.Size(item, Tuning, out int w, out int h);
            return $"{w} × {h} lugares (hoy {parador.Bag.Grid.Width} × {parador.Bag.Grid.Height})";
        }

        private void Tell(string text, bool good)
        {
            Feedback = text;
            FeedbackGood = good;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
