using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Banking;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// Demo grabada del Parador (H3.2, parte A). Con "-demo-parador &lt;carpeta&gt;" el jugador arranca en el Parador con plata
    /// sucia y cuenta abierta: mira el lugar, entra al bar, le lava una parte a Cacho, guarda otra en el escondite, sale a la
    /// ruta y viaja a la Ciudad; ahí entra por el Puente, vuelve a salir y elige el Parador. Cada frame se guarda como JPG.
    /// Con "-demo-mercado &lt;carpeta&gt;" (parte B) va a la computadora, compra la mochila mediana y las ganzúas, mira la
    /// mochila nueva y juega tres tiros en la ruleta (los números están elegidos para mostrar ganar, perder y el cartel).
    /// </summary>
    public sealed class ParadorDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 150;
        private const float Arrive = 0.35f;
        private const int StartingCash = 38000;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private ParadorController parador;
        [SerializeField] private BankController bank;
        [SerializeField] private ParadorHud hud;
        [SerializeField] private MarketController market;
        [SerializeField] private RouletteController roulette;
        [SerializeField] private InventoryUi inventory;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 8f;
        private bool finished;
        private bool marketDemo;

        private sealed class Step
        {
            public string Name;
            public Func<float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public Action Begin;
            public bool Begun;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-parador");
            if (folder == null)
            {
                folder = CommandLine.Get("-demo-mercado");
                marketDemo = folder != null;
            }
            if (folder == null)
            {
                enabled = false;
                return;
            }
            Directory.CreateDirectory(folder);
            Time.captureFramerate = FramesPerSecond;
            QualitySettings.vSyncCount = 0;
            shoulderCamera.ExternalControl = true;
        }

        private void Start()
        {
            character.SetInputSource(this);
            yaw = character.State.FacingYaw;
            if (marketDemo)
            {
                bank.Bag.AddCash(MarketCash);
                bank.Bag.Grid.TryPlace(new LootItem("Notebook", 900, 3, 2, ItemRarity.Uncommon), 0, 0, false);
                bank.Bag.Grid.TryPlace(new LootItem("Celular", 250, 1, 2), 3, 0, false);
                BuildMarketSteps();
                StartCoroutine(Record());
                return;
            }
            bank.Bag.AddCash(StartingCash);
            bank.State.Account.Open(); // la cuenta se abre en el banco como vecino (demo -Banco); acá ya viene abierta
            BuildSteps();
            StartCoroutine(Record());
        }

        /// <summary>Punto del Parador en metros desde la esquina sudoeste del predio (X este, Z norte).</summary>
        private Vector3 P(float x, float z) => parador.OriginPosition + new Vector3(x, 0f, z);

        private void BuildSteps()
        {
            Vector3 cacho = parador.CachoPosition + Vector3.forward * 2f;
            Add("mirar el bar", t => t >= 2.5f, (s, t) => Face(P(48f, 32f)));
            Add("mirar las piezas", t => t >= 1.6f, (s, t) => Face(P(76f, 24f)));
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            Walk("ir a la barra", parador.CachoPosition);
            Add("hablarle a Cacho", t => t >= 2.2f, (s, t) => Face(cacho));
            Add("rueda: lavar", t => t >= 0.9f, (s, t) => Face(cacho), () => parador.Select(ParadorController.Window.Launder));
            Add("abrir lavar (E)", t => t >= 1.2f, (s, t) => Face(cacho), () => parador.OpenWindow(ParadorController.Window.Launder));
            Add("bajar el monto", t => t >= 1.4f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "menos"; parador.SetAmount(20000); });
            Add("lavar", t => t >= 3.4f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "lavar"; parador.Launder(); });
            Add("cerrar", t => t >= 0.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "cerrar"; parador.CloseWindow(); });
            Add("rueda: escondite", t => t >= 1.0f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = null; parador.Select(ParadorController.Window.Stash); });
            Add("abrir el escondite (E)", t => t >= 1.2f, (s, t) => Face(cacho), () => parador.OpenWindow(ParadorController.Window.Stash));
            Add("elegir cuánto", t => t >= 1.2f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "menos"; parador.SetAmount(15000); });
            Add("guardar", t => t >= 3.4f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "guardar"; parador.Deposit(); });
            Add("cerrar", t => t >= 0.8f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "cerrar"; parador.CloseWindow(); });
            Add("pausa", t => t >= 0.6f, (s, t) => Face(cacho), () => ParadorHud.Highlight = null);
            Walk("salir del bar", P(45.2f, 32.2f));
            Walk("a la galería", P(45.2f, 25.5f));
            Walk("a la playa", P(45.2f, 22f));
            Walk("rodear el surtidor", P(30f, 20f));
            Walk("hacia el arco", P(20f, 3f));
            Walk("salir a la ruta", P(20f, -7.5f));
            Add("¿a dónde vas?", t => t >= 2.4f, (s, t) => Face(P(60f, -8f)));
            Add("viajar a la Ciudad (1)", t => !parador.Travel.Active && t > 0.2f, (s, t) => Look(),
                () => parador.StartTravel(TravelDestination.Ciudad));
            Add("mirar la Ciudad", t => t >= 2.4f, (s, t) => Face(parador.CityArrivalPosition + parador.CityArrivalForward * 40f),
                () => yaw = character.State.FacingYaw);
            Walk("entrar a la Ciudad", parador.CityArrivalPosition + parador.CityArrivalForward * 22f);
            Add("leer", t => t >= 2.2f, (s, t) => Look());
            Walk("volver al Cordón", parador.CityArrivalPosition + parador.CityArrivalForward * 3f);
            Add("¿a dónde vas?", t => t >= 2.6f, (s, t) => Face(parador.CityArrivalPosition - parador.CityArrivalForward * 30f));
            Add("viajar al Parador (1)", t => !parador.Travel.Active && t > 0.2f, (s, t) => Look(),
                () => parador.StartTravel(TravelDestination.Parador));
            Add("llegar", t => t >= 3.0f, (s, t) => Face(P(48f, 32f)), () => yaw = character.State.FacingYaw);
        }

        private const int MarketCash = 40000;

        /// <summary>Parte B: la computadora (mochila mediana y ganzúas) y la ruleta (ganar, perder y un pleno grande).</summary>
        private void BuildMarketSteps()
        {
            Vector3 screen = P(55f, 44.3f) + Vector3.up;
            Vector3 wheelSpot = P(63.9f, 38.5f);
            Add("mirar el bar", t => t >= 1.8f, (s, t) => Face(P(48f, 32f)));
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            Walk("cruzar el salón", P(52.5f, 38f));
            Walk("ir a la computadora", P(55f, 42.4f));
            Add("mirar la computadora", t => t >= 1.8f, (s, t) => Face(screen));
            Add("entrar (E)", t => t >= 2.2f, (s, t) => Face(screen), () => market.Open());
            Add("elegir la mochila mediana", t => t >= 1.4f, (s, t) => Face(screen), () => { market.Select(0); ParadorHud.Highlight = "comprar0"; });
            Add("¿comprar?", t => t >= 2.2f, (s, t) => Face(screen), () => market.Ask(MarketItem.MediumBag, quick: false));
            Add("comprar", t => t >= 3.0f, (s, t) => Face(screen), () => { ParadorHud.Highlight = "confirmar"; market.ConfirmBuy(); });
            Add("las ganzúas, con Ctrl", t => t >= 3.2f, (s, t) => Face(screen),
                () => { market.Select(2); ParadorHud.Highlight = "comprar2"; market.Ask(MarketItem.Lockpicks, quick: true); });
            Add("la pestaña Vehículos", t => t >= 2.6f, (s, t) => Face(screen),
                () => { ParadorHud.Highlight = null; market.SetTab(MarketController.Tab.Vehicles); });
            Add("cerrar", t => t >= 0.6f, (s, t) => Face(screen), () => { ParadorHud.Highlight = "cerrar"; market.Close(); });
            Add("abrir la mochila", t => t >= 3.4f, (s, t) => Face(screen), () => { ParadorHud.Highlight = null; inventory.DemoBackpack(true); });
            Add("cerrar la mochila", t => t >= 0.6f, (s, t) => Face(screen), () => inventory.DemoBackpack(false));
            Walk("hacia la timba", P(56.5f, 36.5f));
            Walk("frente a la puerta de la timba", P(57.2f, 33f));
            Walk("entrar a la timba", P(58.8f, 33f));
            Walk("rodear el truco", P(61f, 35.5f));
            Walk("a la mesa de ruleta", P(63f, 36.4f));
            Add("mirar la mesa", t => t >= 1.6f, (s, t) => Face(wheelSpot));
            Add("jugar (E)", t => t >= 1.6f, (s, t) => Face(wheelSpot), () => roulette.Open());
            // Primer tiro: $ 1.000 al 14 y $ 5.000 a rojo; sale el 14
            Add("ficha de $ 1.000", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => roulette.SetChip(1));
            Add("al 14", t => t >= 1.2f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "n14"; roulette.Bet(RouletteBet.On(14)); });
            Add("ficha de $ 5.000", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = null; roulette.SetChip(2); });
            Add("a rojo", t => t >= 1.4f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "rojo"; roulette.Bet(new RouletteBet(RouletteBetKind.Red)); });
            Add("girar", t => !roulette.Table.Spinning && t > 0.3f, (s, t) => Face(wheelSpot),
                () => { ParadorHud.Highlight = "girar"; roulette.ForceNext(14); roulette.Spin(); });
            Add("cobrar", t => t >= 3.4f, (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
            // Segundo tiro: $ 5.000 a negro y $ 5.000 a par; sale el cero
            Add("sacar todo", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "borrar"; roulette.ClearBets(); });
            Add("a negro", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "negro"; roulette.Bet(new RouletteBet(RouletteBetKind.Black)); });
            Add("a par", t => t >= 1.2f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "par"; roulette.Bet(new RouletteBet(RouletteBetKind.Even)); });
            Add("girar otra vez", t => !roulette.Table.Spinning && t > 0.3f, (s, t) => Face(wheelSpot),
                () => { ParadorHud.Highlight = "girar"; roulette.ForceNext(0); roulette.Spin(); });
            Add("perder", t => t >= 3.0f, (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
            // Tercero: $ 10.000 (el tope) a un pleno, el 7; sale el 7: cartel
            Add("sacar todo", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "borrar"; roulette.ClearBets(); });
            Add("al 7", t => t >= 0.8f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = "n7"; roulette.Bet(RouletteBet.On(7)); });
            Add("al 7 otra ficha", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => roulette.Bet(RouletteBet.On(7)));
            Add("pasarse del tope", t => t >= 2.2f, (s, t) => Face(wheelSpot), () => roulette.Bet(RouletteBet.On(8)));
            Add("girar el pleno", t => !roulette.Table.Spinning && t > 0.3f, (s, t) => Face(wheelSpot),
                () => { ParadorHud.Highlight = "girar"; roulette.ForceNext(7); roulette.Spin(); });
            Add("premio grande", t => t >= 4.5f, (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
            Add("cerrar", t => t >= 1.5f, (s, t) => Face(wheelSpot), () => { ParadorHud.Highlight = null; roulette.Close(); });
        }

        private void Walk(string name, Vector3 target) =>
            Add(name, t => Reached(character.State, target) || t > 25f, (s, t) => GoTo(s, target));

        private void Add(string name, Func<float, bool> done, Func<CharacterState, float, CharacterInput> input, Action begin = null) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, Begin = begin });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished || steps.Count == 0) return Look();
            Step step = steps[stepIndex];
            if (!step.Begun)
            {
                step.Begun = true;
                step.Begin?.Invoke();
            }
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(stepTime))
            {
                Debug.Log($"[Litoral] Demo Parador: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s " +
                    $"(efectivo {bank.Bag.Cash}, cuenta {bank.State.Account.Balance}, escondite {parador.Stash.Amount}, en el Parador {parador.InParador})");
                stepIndex++;
                stepTime = 0f;
                if (stepIndex >= steps.Count) finished = true;
            }
            return input;
        }

        private void LateUpdate()
        {
            shoulderCamera.Yaw = yaw;
            shoulderCamera.Pitch = pitch;
        }

        private IEnumerator Record()
        {
            int frameIndex = 0;
            while (!finished && frameIndex < MaxFrames)
            {
                yield return new WaitForEndOfFrame();
                if (Time.frameCount < WarmupFrames) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frameIndex:D5}.jpg"), shot.EncodeToJPG(90));
                Destroy(shot);
                frameIndex++;
            }
            Debug.Log($"[Litoral] Demo del Parador grabada: {frameIndex} cuadros en {folder}");
            CommandLine.Quit();
        }

        private static bool Reached(CharacterState s, Vector3 target)
        {
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            return dx * dx + dz * dz <= Arrive * Arrive;
        }

        private static float Heading(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        private CharacterInput Face(Vector3 target)
        {
            Vector3 position = character.State.Position.ToUnity();
            yaw = Mathf.MoveTowardsAngle(yaw, Heading(position, target), 160f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 8f, 10f / FramesPerSecond);
            return Look();
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 220f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 8f, 10f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
