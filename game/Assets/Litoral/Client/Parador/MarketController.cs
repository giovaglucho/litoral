using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// H3.2 parte B: la computadora vieja del Parador con el mercado negro. Pestaña Equipo (sección Básico: mochila mediana,
    /// bolso grande y juego de ganzúas); Vehículos y Construcción se ven en gris con el motivo. Se paga con el efectivo encima.
    /// Clic (o E) pide confirmar; Ctrl + clic compra directo. Las reglas están en <see cref="MarketSystem"/>.
    /// </summary>
    public sealed class MarketController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;

        public enum Tab { Equipment, Vehicles, Building }

        public static readonly MarketItem[] Basic = { MarketItem.MediumBag, MarketItem.BigBag, MarketItem.Lockpicks };

        [SerializeField] private ParadorController parador;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private ShopHeistController heist;
        [Tooltip("Dónde se para el que usa la computadora (marca Parador_Computadora)")]
        [SerializeField] private Transform computer;

        public MarketTuning Tuning { get; private set; }
        public Loadout Loadout { get; } = new Loadout();
        public bool IsOpen { get; private set; }
        public bool Near { get; private set; }
        public Tab Current { get; private set; }
        public int Selected { get; private set; }
        /// <summary>Lo que espera la confirmación ("¿Comprar…?"), o null.</summary>
        public MarketItem? Confirming { get; private set; }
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
                if (!Near || !parador.CanUse) Close();
                else UpdateWindow();
            }
            else if (Near && parador.CanUse && keyboard.Active && !ModalUi.Open && Input.GetKeyDown(UseKey))
            {
                Open();
            }
        }

        public void Open()
        {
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

        /// <summary>Clic en el precio: pide confirmar (o compra directo con Ctrl).</summary>
        public void Ask(MarketItem item, bool quick)
        {
            Selected = System.Array.IndexOf(Basic, item);
            MarketRefusal refusal = MarketSystem.CanBuy(item, parador.Bag, Loadout, Tuning);
            if (refusal != MarketRefusal.None)
            {
                Tell(RefusalText(item, refusal), false);
                return;
            }
            Feedback = null;
            if (quick) Buy(item);
            else Confirming = item;
        }

        public void ConfirmBuy()
        {
            if (Confirming == null) return;
            MarketItem item = Confirming.Value;
            Confirming = null;
            Buy(item);
        }

        public void CancelConfirm() => Confirming = null;

        private void Buy(MarketItem item)
        {
            MarketRefusal refusal = MarketSystem.Buy(item, parador.Bag, Loadout, Tuning);
            if (refusal != MarketRefusal.None)
            {
                Tell(RefusalText(item, refusal), false);
                return;
            }
            parador.Click();
            ApplyLoadout();
            Tell(item == MarketItem.Lockpicks
                ? "Compraste el juego de ganzúas: la puerta y las vitrinas se abren 30 % más rápido sin romper."
                : $"Compraste {Name(item)}: ahora tenés {parador.Bag.Grid.Width} × {parador.Bag.Grid.Height} lugares. Lo que llevabas pasó a la nueva.", true);
            Debug.Log($"[Litoral] Mercado negro: compró {item} por {Tuning.Price(item)}; mochila {parador.Bag.Grid.Width}x{parador.Bag.Grid.Height}, ganzúas {Loadout.Lockpicks}");
        }

        /// <summary>Lo comprado que cambia los golpes (las ganzúas).</summary>
        private void ApplyLoadout()
        {
            if (heist.Tuning != null) heist.Tuning.PickTimeFactor = Loadout.Lockpicks ? Tuning.LockpicksTimeFactor : 1f;
        }

        public bool Owns(MarketItem item) => MarketSystem.Owns(item, parador.Bag, Loadout, Tuning);

        public MarketRefusal CanBuy(MarketItem item) => MarketSystem.CanBuy(item, parador.Bag, Loadout, Tuning);

        public string RefusalText(MarketItem item, MarketRefusal refusal)
        {
            switch (refusal)
            {
                case MarketRefusal.NoCash: return $"No te alcanza: {Name(item)} sale {ParadorController.Money(Tuning.Price(item))} en efectivo y tenés {ParadorController.Money(parador.Bag.Cash)} encima.";
                case MarketRefusal.Owned: return "Ya lo tenés.";
                case MarketRefusal.Smaller: return "Ya tenés una mochila más grande.";
                default: return "";
            }
        }

        public static string Name(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return "la mochila mediana";
                case MarketItem.BigBag: return "el bolso grande";
                default: return "el juego de ganzúas";
            }
        }

        public static string Title(MarketItem item)
        {
            switch (item)
            {
                case MarketItem.MediumBag: return "Mochila mediana";
                case MarketItem.BigBag: return "Bolso grande";
                default: return "Juego de ganzúas";
            }
        }

        public string Detail(MarketItem item)
        {
            if (item == MarketItem.Lockpicks)
                return $"Puerta y vitrinas sin romper, {Mathf.RoundToInt((1f - Tuning.LockpicksTimeFactor) * 100f)} % más rápido";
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
