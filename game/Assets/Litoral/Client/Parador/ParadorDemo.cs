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
    /// sucia y cuenta abierta: mira el lugar, entra al bar, le guarda plata a Cacho en el escondite, sale a la
    /// ruta y viaja a la Ciudad; ahí entra por el Puente, vuelve a salir y elige el Parador. Cada frame se guarda como JPG.
    /// Con "-demo-cacho &lt;carpeta&gt;" (o "-demo-mercado"; sesión 19) recorre el menú de Cacho (Mercado negro, Envíos en gris,
    /// Escondite, Hablar), abre el mercado desde Cacho, compra la mochila mediana y ganzúas (que van a la mochila) y juega una
    /// tirada de la ruleta con fichas (el número está elegido).
    /// Con "-demo-fichas &lt;carpeta&gt;" (sesión 19, tarea 3) va directo a la timba con $ 60.000 en tres pilas: Cambiar (compra
    /// fichas con el efectivo), Tab a Jugar, apuesta con fichas, gana en fichas, las vuelve a cambiar por efectivo y abre la
    /// mochila con las pilas de plata.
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
        private bool chipsDemo;
        private const int ChipsCash = 60000;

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
                folder = CommandLine.Get("-demo-mercado") ?? CommandLine.Get("-demo-cacho");
                marketDemo = folder != null;
            }
            if (folder == null)
            {
                folder = CommandLine.Get("-demo-fichas");
                chipsDemo = folder != null;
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
            if (chipsDemo)
            {
                bank.Bag.AddCash(ChipsCash);
                bank.Bag.Grid.Add(new LootItem(LootItem.LockpickName, 50, 1, 1, ItemRarity.Common, 20), 3);
                BuildChipsSteps();
                StartCoroutine(Record());
                return;
            }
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
            Add("rueda: escondite", t => t >= 1.0f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = null; parador.Select(ParadorController.CachoOption.Stash); });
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

        private const int MarketCash = 30000;

        /// <summary>Parte B: la computadora (mochila mediana y ganzúas) y la ruleta (ganar, perder y un pleno grande).</summary>
        private void BuildMarketSteps()
        {
            Vector3 cacho = parador.CachoPosition + Vector3.forward * 2f;
            Vector3 wheelSpot = P(63.9f, 38.5f);
            void Choose(string name, ParadorController.CachoOption option, float seconds) =>
                Add(name, t => t >= seconds, (s, t) => Face(cacho), () => parador.Select(option));

            // 1. Cacho: Mercado negro · Envíos · Escondite · Hablar (sin lavar)
            Add("mirar el bar", t => t >= 1.6f, (s, t) => Face(P(48f, 32f)));
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            Walk("ir a la barra", parador.CachoPosition);
            Choose("el menú de Cacho", ParadorController.CachoOption.Market, 2.2f);
            Choose("rueda: Envíos (llega con el árbol)", ParadorController.CachoOption.Shipments, 2.2f);
            Choose("rueda: Escondite", ParadorController.CachoOption.Stash, 1.2f);
            Choose("rueda: Hablar", ParadorController.CachoOption.Talk, 1.2f);
            Choose("rueda: Mercado negro", ParadorController.CachoOption.Market, 1.4f);
            Add("abrir el mercado (E)", t => t >= 2.0f, (s, t) => Face(cacho), () => parador.Use(ParadorController.CachoOption.Market));

            // 2. El mercado negro desde Cacho: mochila mediana y ganzúas (objeto de la mochila, de a 5 con Ctrl)
            Add("elegir la mochila mediana", t => t >= 1.2f, (s, t) => Face(cacho), () => { market.Select(0); ParadorHud.Highlight = "comprar0"; });
            Add("¿comprar?", t => t >= 2.0f, (s, t) => Face(cacho), () => market.Ask(MarketItem.MediumBag, quick: false));
            Add("comprar", t => t >= 2.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "confirmar"; market.ConfirmBuy(); });
            Add("elegir la ganzúa", t => t >= 1.6f, (s, t) => Face(cacho), () => { market.Select(2); ParadorHud.Highlight = "comprar2"; });
            Add("una ganzúa", t => t >= 2.4f, (s, t) => Face(cacho), () => market.Ask(MarketItem.Lockpick, quick: false));
            Add("comprar una", t => t >= 2.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "confirmar"; market.ConfirmBuy(); });
            Add("cinco más, con Ctrl", t => t >= 3.4f, (s, t) => Face(cacho),
                () => { ParadorHud.Highlight = "comprar2"; market.Ask(MarketItem.Lockpick, quick: true); });
            Add("cerrar", t => t >= 0.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "cerrar"; market.Close(); });
            Add("abrir la mochila: 6 ganzúas en una casilla", t => t >= 3.8f, (s, t) => Face(cacho),
                () => { ParadorHud.Highlight = null; inventory.DemoBackpack(true); });
            Add("cerrar la mochila", t => t >= 0.6f, (s, t) => Face(cacho), () => inventory.DemoBackpack(false));

            // 3. La ruleta con fichas: se compran con el efectivo y se juega una tirada
            WalkToRoulette(wheelSpot);
            AddRoulette(wheelSpot, new[] { 4, 2, 0, 0, 0 }, sellBack: false);
        }

        /// <summary>Sesión 19, tarea 3: la plata como objeto y la ruleta con fichas, de la puerta del bar a la timba.</summary>
        private void BuildChipsSteps()
        {
            Vector3 wheelSpot = P(63.9f, 38.5f);
            Add("mirar el bar", t => t >= 1.0f, (s, t) => Face(P(48f, 32f)));
            Add("la mochila: $ 60.000 en tres pilas", t => t >= 3.6f, (s, t) => Face(P(48f, 32f)), () => inventory.DemoBackpack(true));
            Add("cerrar la mochila", t => t >= 0.6f, (s, t) => Face(P(48f, 32f)), () => inventory.DemoBackpack(false));
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            WalkToRoulette(wheelSpot);
            AddRoulette(wheelSpot, new[] { 10, 4, 1, 0, 0 }, sellBack: true);
        }

        private void WalkToRoulette(Vector3 wheelSpot)
        {
            Walk("cruzar el salón", P(52.5f, 38f));
            Walk("hacia la timba", P(56.5f, 36.5f));
            Walk("frente a la puerta de la timba", P(57.2f, 33f));
            Walk("entrar a la timba", P(58.8f, 33f));
            Walk("rodear el truco", P(61f, 35.5f));
            Walk("a la mesa de ruleta", P(63f, 36.4f));
            Add("mirar la mesa", t => t >= 1.2f, (s, t) => Face(wheelSpot));
        }

        /// <summary>Menú Jugar / Cambiar, compra de fichas, una tirada ganada con el 14 y (si <paramref name="sellBack"/>) la vuelta a efectivo.</summary>
        private void AddRoulette(Vector3 wheelSpot, int[] buy, bool sellBack)
        {
            void Do(string name, float seconds, Action begin) => Add(name, t => t >= seconds, (s, t) => Face(wheelSpot), begin);

            Do("el menú: Jugar", 1.6f, () => roulette.Select(RouletteController.TableOption.Play));
            Do("rueda: Cambiar", 1.6f, () => roulette.Select(RouletteController.TableOption.Exchange));
            Do("cambiar (E)", 1.4f, () => roulette.Use(RouletteController.TableOption.Exchange));
            for (int i = 0; i < buy.Length; i++)
            {
                if (buy[i] == 0) continue;
                int chip = i, count = buy[i];
                Do($"{count} fichas de {ParadorController.Money(roulette.Tuning.ChipValues[chip])}", 1.1f,
                    () => { ParadorHud.Highlight = "mas" + chip; roulette.SetQuantity(chip, count); });
            }
            Do("comprar fichas", 2.4f, () => { ParadorHud.Highlight = "confirmar"; roulette.ConfirmExchange(); });
            Do("Tab: a jugar", 1.2f, () => { ParadorHud.Highlight = "cambiar"; roulette.Show(RouletteController.Window.Play); });
            // Espera una tirada con tiempo para apostar (se ve la cuenta regresiva correr).
            Add("esperar las apuestas abiertas", t => (roulette.Table.Open && roulette.SecondsLeft <= 15 && roulette.SecondsLeft >= 11 && t > 1.2f) || t > 60f,
                (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
            Do("ficha de $ 1.000", 0.8f, () => { roulette.SetChip(0); roulette.ForceNext(14); });
            Do("al 14", 0.8f, () => { ParadorHud.Highlight = "n14"; roulette.Bet(RouletteBet.On(14)); });
            Do("al 14, otra", 0.8f, () => roulette.Bet(RouletteBet.On(14)));
            Do("ficha de $ 5.000", 0.8f, () => { ParadorHud.Highlight = null; roulette.SetChip(1); });
            Do("a rojo", 0.8f, () => { ParadorHud.Highlight = "rojo"; roulette.Bet(new RouletteBet(RouletteBetKind.Red)); });
            Do("a negro", 0.8f, () => { ParadorHud.Highlight = "negro"; roulette.Bet(new RouletteBet(RouletteBetKind.Black)); });
            Do("clic derecho: saca la del negro", 1.0f, () => roulette.Unbet(new RouletteBet(RouletteBetKind.Black)));
            Add("esperar el no va más", t => roulette.Table.Spinning || t > 30f, (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
            Do("intentar apostar girando", 1.6f, () => roulette.Bet(RouletteBet.On(3)));
            Add("gira", t => !roulette.Table.Spinning || t > 20f, (s, t) => Face(wheelSpot));
            Do("paga en fichas", 5.0f, null);
            if (sellBack)
            {
                Do("Tab: al cambio", 1.4f, () => { ParadorHud.Highlight = "cambiar"; roulette.Show(RouletteController.Window.Exchange); });
                Do("pestaña Dinero", 1.4f, () => { ParadorHud.Highlight = "dinero"; roulette.SetTab(false); });
                for (int i = 0; i < roulette.Tuning.ChipCount; i++)
                {
                    int chip = i;
                    Add($"vender todas las de {i}", t => t >= (roulette.Owned(chip) > 0 ? 0.9f : 0f), (s, t) => Face(wheelSpot),
                        () => { ParadorHud.Highlight = "max" + chip; roulette.SetQuantity(chip, roulette.MaxQuantity(chip)); });
                }
                Do("cambiar por efectivo", 2.6f, () => { ParadorHud.Highlight = "confirmar"; roulette.ConfirmExchange(); });
                Do("cerrar", 0.8f, () => { ParadorHud.Highlight = "cerrar"; roulette.Close(); });
                Do("la mochila: más pilas de plata", 4.2f, () => { ParadorHud.Highlight = null; inventory.DemoBackpack(true); });
                Do("cerrar la mochila", 0.8f, () => inventory.DemoBackpack(false));
            }
            else
            {
                Do("cerrar", 1.0f, () => { ParadorHud.Highlight = "cerrar"; roulette.Close(); });
                Do("la mochila: fichas ganadas", 3.6f, () => { ParadorHud.Highlight = null; inventory.DemoBackpack(true); });
                Do("cerrar la mochila", 0.8f, () => inventory.DemoBackpack(false));
            }
            Add("final", t => t >= 1.0f, (s, t) => Face(wheelSpot), () => ParadorHud.Highlight = null);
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
