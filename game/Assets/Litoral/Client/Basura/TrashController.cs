using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Robo;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEngine;

namespace Litoral.Client.Trash
{
    /// <summary>
    /// Contenedores de basura (GDD 3.0): corre <see cref="TrashSystem"/> en cada tick y lee E (un toque abre el más
    /// cercano). Cualquiera los revisa, vecino o ladrón, sin alarma. La grilla la muestra la ventana de inventario.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class TrashController : MonoBehaviour
    {
        public const KeyCode UseKey = KeyCode.E;

        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private TrashSettings settings;
        [Tooltip("Cada contenedor de la vereda")]
        [SerializeField] private Transform[] bins;
        [SerializeField] private AudioSource clickSource;

        private TrashTuning tuning;
        private bool pressLatched;

        public TrashState State { get; private set; }
        public TrashTuning Tuning => tuning;
        public Backpack Bag => heist.Bag;
        public IReadOnlyList<Transform> Bins => bins;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Demo grabada: un toque de la tecla.</summary>
        public void Press() => pressLatched = true;

        private void Awake()
        {
            tuning = settings.ToTuning();
            State = new TrashState(CommandLine.Has("-semilla") ? int.Parse(CommandLine.Get("-semilla")) + 11 : System.Environment.TickCount);
            for (int i = 0; i < bins.Length; i++)
            {
                TrashSystem.AddBin(State, "contenedor-" + (i + 1), bins[i].position.ToSimulation(), tuning);
            }
            if (clickSource != null) clickSource.clip = ProceduralSounds.Click();
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void Update()
        {
            if (keyboard.Active && !keyboard.Frozen && Input.GetKeyDown(UseKey)) pressLatched = true;
        }

        private void OnTick(float deltaTime)
        {
            var input = new TrashInput { PressUse = pressLatched };
            pressLatched = false;
            TrashSystem.Tick(State, player.State, input, heist.Bag, tuning, deltaTime);
            foreach (TrashEvent e in State.Events) OnEvent(e);
        }

        /// <summary>Cerrar desde la ventana (Tab, Esc o Cerrar).</summary>
        public void Close() => TrashSystem.Close(State);

        /// <summary>Abre un paquete (clic derecho → Abrir) en esa grilla.</summary>
        public GridItem OpenPackage(GridInventory grid, GridItem package) =>
            TrashSystem.OpenPackage(State, grid, package, tuning);

        private void OnEvent(TrashEvent e)
        {
            switch (e)
            {
                case TrashEvent.CashFound:
                    if (clickSource != null) clickSource.Play();
                    Say("+ " + Money(State.LastCash) + " EN EFECTIVO", "Estaba en la basura. Pasala a la mochila si te entra: cada casilla junta hasta $ 25.000.");
                    break;
                case TrashEvent.PackageOpened:
                    if (clickSource != null) clickSource.Play();
                    Say("ABRISTE EL PAQUETE", "Adentro había: " + State.LastPackage + ".");
                    break;
            }
        }

        /// <summary>Lo que falta para que ese contenedor se vuelva a llenar (0 si ya está lleno).</summary>
        public float SecondsToRefill(TrashBin bin) => bin.Touched ? Mathf.Max(0f, (float)(bin.RefillAt - State.Time)) : 0f;

        public static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }

        private void Say(string title, string text)
        {
            MessageTitle = title;
            MessageText = text;
            MessageTime = Time.time;
        }

        public static string Money(int amount) => Litoral.Client.Interface.HudKit.Money(amount);
    }
}
