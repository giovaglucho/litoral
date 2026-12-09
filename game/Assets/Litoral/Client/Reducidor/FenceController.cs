using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Robo;
using Litoral.Client.Roles;
using Litoral.Simulation.Fencing;
using UnityEngine;

namespace Litoral.Client.Fencing
{
    /// <summary>
    /// H2.4: el reducidor atiende desde un furgón que cambia de lugar. Corre <see cref="FenceSystem"/> en cada tick,
    /// mueve el furgón cuando se muda, muestra la plata sobre la mesa y lee el teclado
    /// (E abre la venta; F, mantenida, junta la plata). Las reglas las decide la simulación.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class FenceController : MonoBehaviour
    {
        /// <summary>Opciones del menú junto a la mesa (la rueda elige, la E usa; GDD §17).</summary>
        public const int TradeOption = 0, CollectOption = 1;

        private readonly Litoral.Client.Interface.MenuCursor cursor = new Litoral.Client.Interface.MenuCursor();
        private int lastTableCash;

        /// <summary>La opción elegida del menú (la de las demos si están empujando).</summary>
        public int Selected => CollectOverride ? CollectOption : cursor.Index;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private Litoral.Client.Fame.FameController fame;
        [SerializeField] private FenceSettings settings;
        [Tooltip("Raíz del furgón con la mesa y el reducidor (se mueve entera)")]
        [SerializeField] private Transform van;
        [Tooltip("Dónde se para el jugador frente a la mesa (hijo del furgón)")]
        [SerializeField] private Transform counter;
        [Tooltip("Lugares donde estaciona (posición y orientación del furgón)")]
        [SerializeField] private Transform[] spots;
        [Tooltip("Fajos de billetes sobre la mesa (se muestran según cuánto pagó)")]
        [SerializeField] private GameObject[] cashStacks;
        [SerializeField] private AudioSource clickSource;

        private FenceTuning tuning;
        private readonly List<FenceSpot> places = new List<FenceSpot>();
        private bool tradePressed;

        public FenceState State { get; private set; }
        public FenceTuning Tuning => tuning;
        public Vector3 CounterPosition => counter.position;
        public Vector3 VanPosition => van.position;
        public string SpotName => settings.SpotName(State.Spot);

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Demo grabada: pide abrir la venta en el próximo tick.</summary>
        public bool OpenOverride { get; set; }
        /// <summary>Demo grabada: mantiene la tecla de juntar la plata.</summary>
        public bool CollectOverride { get; set; }

        /// <summary>Puede vender: ladrón en la Ciudad o cualquiera en el Cordón (nunca el vecino).</summary>
        public bool CanSell => roles.Role != null ? roles.Role.CanSellLoot : !monitor.InCity;

        private void Awake()
        {
            tuning = settings.ToTuning();
            // El mostrador, en los ejes del furgón: así se sabe dónde queda en cada lugar.
            Vector3 local = van.InverseTransformPoint(counter.position);
            for (int i = 0; i < spots.Length; i++)
            {
                places.Add(new FenceSpot
                {
                    Name = settings.SpotName(i),
                    Table = spots[i].TransformPoint(local).ToSimulation(),
                });
            }
            clickSource.clip = ProceduralSounds.Click();
            State = new FenceState(tuning);
            PlaceVan();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void Update()
        {
            KeyCode use = Litoral.Client.Interface.MenuCursor.UseKey;
            if (State.Near)
            {
                cursor.Update(this, 2, locked: Input.GetKey(use) || Litoral.Client.Inventory.ModalUi.Open);
                // Cuando aparece plata sobre la mesa, lo próximo es juntarla: queda elegido.
                if (State.TableCash > 0 && lastTableCash == 0) cursor.Set(CollectOption);
                if (keyboard.Active && cursor.Index == TradeOption && Input.GetKeyDown(use)) tradePressed = true;
            }
            else cursor.Reset();
            lastTableCash = State.TableCash;
            UpdateCash();
        }

        private void OnTick(float deltaTime)
        {
            var input = new FenceInput
            {
                OpenTrade = tradePressed || OpenOverride,
                HoldCollect = CollectOverride || (keyboard.Active && cursor.Index == CollectOption && Input.GetKey(Litoral.Client.Interface.MenuCursor.UseKey)),
            };
            tradePressed = false;
            OpenOverride = false;
            State.PriceFactor = fame.PriceFactor;
            FenceSystem.Tick(State, player.State, CanSell, input, heist.Bag, tuning, places, deltaTime);
            foreach (FenceEvent e in State.Events)
            {
                OnEvent(e);
                Happened?.Invoke(e);
            }
        }

        /// <summary>Lo que pasó en el tick (para la misión guiada).</summary>
        public event System.Action<FenceEvent> Happened;

        private void OnEvent(FenceEvent e)
        {
            switch (e)
            {
                case FenceEvent.Sold:
                    clickSource.Play();
                    heist.ConfirmEscape(true);
                    Say("VENDIDO", $"El reducidor dejó {Money(State.LastSale)} sobre la mesa: juntalos (mantené E).", true);
                    break;
                case FenceEvent.Collected:
                    clickSource.Play();
                    if (State.TableCash > 0)
                        Say("+ " + Money(State.LastCollected) + " EN EFECTIVO",
                            $"No te entra todo: quedan {Money(State.TableCash)} sobre la mesa. Hacé lugar en la mochila y volvé a juntar.", false);
                    else
                        Say("+ " + Money(State.LastCollected) + " EN EFECTIVO",
                            $"Juntaste la plata. Llevás encima {Money(heist.Bag.Cash)}: es plata sucia, se pierde si te agarran.", true);
                    break;
                case FenceEvent.NoRoom:
                    Say("NO TE ENTRA", $"La mochila está llena: hacé lugar para juntar los {Money(State.TableCash)} de la mesa.", false);
                    break;
                case FenceEvent.CollectCancelled:
                    Say("TE MOVISTE", "La plata sigue sobre la mesa: hay que quedarse quieto hasta juntarla toda.", false);
                    break;
                case FenceEvent.Relocated:
                    PlaceVan();
                    Say("EL REDUCIDOR SE MUDÓ", "Ahora atiende " + SpotName + ".", true);
                    break;
            }
        }

        /// <summary>Vende lo ofrecido (botón "Vender" de la ventana).</summary>
        public void Sell()
        {
            // Se vende desde la ventana, fuera del tick: el aviso se da acá (el tick siguiente limpia los eventos sin leerlos).
            if (FenceSystem.Sell(State, tuning) <= 0) return;
            OnEvent(FenceEvent.Sold);
            Happened?.Invoke(FenceEvent.Sold);
        }

        /// <summary>Cierra la ventana de venta: lo que no se vendió vuelve a la mochila.</summary>
        public void CloseTrade() => FenceSystem.CloseTrade(State, heist.Bag);

        /// <summary>La mochila del jugador (la plata ocupa lugar: lo que no entra queda sobre la mesa).</summary>
        public Litoral.Simulation.Inventory.Backpack Bag => heist.Bag;

        private void PlaceVan()
        {
            if (spots.Length == 0) return;
            Transform spot = spots[State.Spot];
            van.SetPositionAndRotation(spot.position, spot.rotation);
        }

        private void UpdateCash()
        {
            // Un fajo por cada tanto de plata, hasta todos los que hay.
            int visible = State.TableCash <= 0 ? 0 : Mathf.Clamp(1 + State.TableCash / 15000, 1, cashStacks.Length);
            for (int i = 0; i < cashStacks.Length; i++)
            {
                bool show = i < visible;
                if (cashStacks[i].activeSelf != show) cashStacks[i].SetActive(show);
            }
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        public static string Money(int amount) => Litoral.Client.Interface.HudKit.Money(amount);
    }
}
