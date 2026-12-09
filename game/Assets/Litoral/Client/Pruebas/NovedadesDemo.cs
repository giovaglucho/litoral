using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Client.Map;
using Litoral.Client.Options;
using Litoral.Client.Police;
using Litoral.Client.Roles;
using Litoral.Client.Trash;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Demo grabada de las novedades del GDD 3.0. Con "-demo-novedades &lt;carpeta&gt;": el menú de Esc y las opciones,
    /// un contenedor de basura (se revela de a uno, efectivo directo, pasar con doble clic, abrir un paquete), el mapa
    /// grande con su ficha y el GPS, el golpe denunciado con el cerco en el Paso y el códex. Cada cuadro se guarda como JPG.
    /// Con "-captura-novedades &lt;carpeta&gt;" guarda solo algunas fotos fijas (para el códex y la web).
    /// </summary>
    public sealed class NovedadesDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 30;
        private const int MaxFrames = FramesPerSecond * 150;
        private const float Arrive = 0.35f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private PoliceController police;
        [SerializeField] private TrashController trash;
        [SerializeField] private InventoryUi inventory;
        [SerializeField] private GameMenu menu;
        [SerializeField] private BigMap map;
        [SerializeField] private Litoral.Client.Codex.Codex codex;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private bool stillsOnly;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 12f;
        private bool finished;
        private string pendingStill;

        private sealed class Step
        {
            public string Name;
            public Func<float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool HoldMask;
            public Action Begin;
            public bool Begun;
            public string Still;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-novedades");
            if (folder == null)
            {
                folder = CommandLine.Get("-captura-novedades");
                stillsOnly = folder != null;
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

        private TrashBin Bin => trash.State.Bins[0];
        private Vector3 BinPosition => trash.Bins[0].position;

        private void Start()
        {
            Vector3 start = BinPosition + new Vector3(-9f, 0f, -5f);
            yaw = Heading(start, BinPosition);
            character.Teleport(start, yaw);
            monitor.Teleport(start);
            character.SetInputSource(this);
            BuildSteps();
            StartCoroutine(Record());
        }

        /// <summary>El primer contenedor, con lo justo para mostrar todo: basura, efectivo, un anillo y un paquete.</summary>
        private void StockBin()
        {
            TrashBin bin = Bin;
            bin.Grid.Clear();
            bin.Hidden.Clear();
            bin.Hidden.Add(bin.Grid.TryPlace(new LootItem("Basura", 10, 2, 1, ItemRarity.Common, 50), 0, 0, false, 23));
            bin.Hidden.Add(bin.Grid.TryPlace(new LootItem(TrashSystem.CashName, 800, 1, 1), 3, 0, false));
            bin.Hidden.Add(bin.Grid.TryPlace(new LootItem("Anillo", 4000, 1, 1, ItemRarity.Uncommon), 1, 1, false));
            bin.Hidden.Add(bin.Grid.TryPlace(new LootItem("Paquete", 0, 1, 1, ItemRarity.Uncommon, 5, true), 3, 2, false));
            bin.Hidden.Add(bin.Grid.TryPlace(new LootItem("Historieta", 600, 1, 2, ItemRarity.Uncommon), 4, 1, false));
        }

        private GridItem InBin(string name) => FindIn(Bin.Grid.Items, name);
        private GridItem InBag(string name) => FindIn(trash.Bag.Grid.Items, name);

        private static GridItem FindIn(IReadOnlyList<GridItem> items, string name)
        {
            foreach (GridItem item in items) if (item.Item.Name == name) return item;
            return null;
        }

        private void BuildSteps()
        {
            Vector3 bin = BinPosition;
            Vector3 front = bin + new Vector3(-1.3f, 0f, 0f);

            // 1 · Menú de Esc y opciones
            Add("mirar la calle", t => t >= 1.5f, (s, t) => Face(bin));
            Add("Esc: menú", t => t >= 1.6f, (s, t) => Face(bin), begin: () => { menu.OpenMenu(false); GameMenu.Highlight = "Opciones"; }, still: "menu");
            Add("opciones", t => t >= 1.4f, (s, t) => Face(bin), begin: () => { menu.OpenMenu(true); GameMenu.Highlight = "Invertir el mouse"; });
            Add("invertir el mouse", t => t >= 2.4f, (s, t) => Face(bin), begin: () => GameOptions.InvertY = true, still: "opciones");
            Add("volver a dejarlo como estaba", t => t >= 0.6f, (s, t) => Face(bin), begin: () => GameOptions.InvertY = false);
            Add("seguir jugando", t => t >= 0.8f, (s, t) => Face(bin), begin: () => { GameOptions.InvertY = false; menu.CloseMenu(); });

            // 2 · Contenedor de basura
            Walk("ir al contenedor", front);
            Add("mirar el contenedor", t => t >= 1.2f, (s, t) => Face(bin), begin: StockBin, still: "contenedor");
            Add("E: revisar", t => trash.State.Open >= 0 || t > 1f, (s, t) => Face(bin), begin: trash.Press);
            Add("se revela de a uno", t => Bin.Hidden.Count <= 3 || t > 6f, (s, t) => Face(bin), still: "basura-revisando");
            Add("termina de revisar", t => Bin.Hidden.Count == 0 || t > 6f, (s, t) => Face(bin));
            Add("ver lo que había", t => t >= 1.4f, (s, t) => Face(bin), still: "basura");
            Add("doble clic: la basura", t => t >= 0.9f, (s, t) => Face(bin), begin: () => inventory.DemoQuickMove(Bin.Grid, InBin("Basura")));
            Add("doble clic: el anillo", t => t >= 0.9f, (s, t) => Face(bin), begin: () => inventory.DemoQuickMove(Bin.Grid, InBin("Anillo")));
            Add("doble clic: la historieta", t => t >= 0.9f, (s, t) => Face(bin), begin: () => inventory.DemoQuickMove(Bin.Grid, InBin("Historieta")));
            Add("doble clic: el paquete", t => t >= 0.9f, (s, t) => Face(bin), begin: () => inventory.DemoQuickMove(Bin.Grid, InBin("Paquete")));
            Add("clic derecho en el paquete", t => t >= 1.2f, (s, t) => Face(bin),
                begin: () => { inventory.DemoOpenMenu(trash.Bag.Grid, InBag("Paquete")); inventory.DemoMenuHighlight = "Abrir"; }, still: "paquete");
            Add("Abrir", t => t >= 2.4f, (s, t) => Face(bin), begin: () => inventory.DemoChoose("Abrir"));
            Add("cerrar", t => t >= 0.5f, (s, t) => Face(bin), begin: inventory.Close);

            // 3 · Mapa grande y GPS
            Add("M: mapa", t => t >= 2.2f, (s, t) => Face(bin), begin: map.Open, still: "mapa");
            Add("ficha del reducidor", t => t >= 2.6f, (s, t) => Face(bin), begin: () => map.Select(map.FindPlace("Reducidor"), true));
            Add("Llevame (GPS)", t => t >= 2.4f, (s, t) => Face(bin), begin: () =>
            {
                BigMap.Place p = map.FindPlace("Reducidor");
                map.SetDestination(p.Position(), p.Name);
                map.DemoCenter((character.transform.position + p.Position()) / 2f, 1.5f);
            }, still: "mapa-gps");
            Add("acercar: nombres de calles", t => t >= 2.4f, (s, t) => Face(bin), begin: () =>
            {
                map.Select(null, false);
                map.DemoCenter(character.transform.position, 3.2f);
            }, still: "mapa-calles");
            Add("cerrar el mapa", t => t >= 0.4f, (s, t) => Face(bin), begin: map.Close);
            Add("seguir la línea violeta", t => t >= 6f, (s, t) => FollowRoute(s), still: "gps");

            // 4 · Golpe denunciado y cerco en el Paso
            Add("ponerse el pasamontañas", t => roles.Role.IsRobber || t > 6f, (s, t) => Look(), holdMask: true);
            Add("el golpe queda denunciado", t => t >= 3.2f, (s, t) => Look(), begin: heist.DemoDenounce, still: "denunciado");
            Add("el cerco", t => t >= 2.8f, (s, t) => Look(), begin: police.DemoPlaceBlocker, still: "cerco");
            Add("ir al Puente", t => t >= 0.1f, (s, t) => Look(), begin: () =>
            {
                Vector3 start = new Vector3(372f, 0f, 352f);
                if (Physics.Raycast(start + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f)) start.y = hit.point.y;
                yaw = 20f;
                character.Teleport(start, yaw);
                monitor.Teleport(start);
            });
            Add("caminar hacia el Paso", t => police.Force.AnyChasing || t > 14f, (s, t) => GoTo(s, new Vector3(373f, 0f, 396f), walk: t < 3f), still: "cerco-paso");
            Add("¡te vio!", t => t >= 2.2f, (s, t) => GoTo(s, new Vector3(372f, 0f, 330f)), still: "te-vio");

            // 5 · Códex
            Add("escapar lejos", t => t >= 0.1f, (s, t) => Look(), begin: () =>
            {
                Vector3 away = bin + new Vector3(-4f, 0f, 20f);
                character.Teleport(away, 180f);
                monitor.Teleport(away);
            });
            Add("K: códex (efectos)", t => t >= 3f, (s, t) => Look(), begin: () => codex.Open(0), still: "codex");
            Add("cerco en el Paso", t => t >= 2.6f, (s, t) => Look(), begin: () => codex.DemoSelect("Cerco en el Paso"));
            Add("consejos", t => t >= 2.4f, (s, t) => Look(), begin: () => { codex.SetTab(1); codex.DemoSelect("La basura"); }, still: "codex-consejos");
            Add("el mapa", t => t >= 2.4f, (s, t) => Look(), begin: () => codex.DemoSelect("El mapa"));
            Add("cerrar", t => t >= 1.5f, (s, t) => Look(), begin: codex.Close);
        }

        private void Walk(string name, Vector3 target) =>
            Add(name, t => Reached(character.State, target) || t > 20f, (s, t) => GoTo(s, target));

        private void Add(string name, Func<float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool holdMask = false, Action begin = null, string still = null) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask, Begin = begin, Still = still });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished || steps.Count == 0) return Look();
            Step step = steps[stepIndex];
            if (!step.Begun)
            {
                step.Begun = true;
                step.Begin?.Invoke();
            }
            roles.ForceHoldMask = step.HoldMask;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            // La foto fija, a mitad del paso
            if (step.Still != null && pendingStill == null && stepTime >= 0.9f)
            {
                pendingStill = step.Still;
                step.Still = null;
            }
            if (step.Done(stepTime))
            {
                Debug.Log($"[Litoral] Demo novedades: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s");
                stepIndex++;
                stepTime = 0f;
                roles.ForceHoldMask = false;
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
                bool still = pendingStill != null;
                if (stillsOnly && !still) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                if (!stillsOnly) File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frameIndex:D5}.jpg"), shot.EncodeToJPG(90));
                if (still) File.WriteAllBytes(Path.Combine(folder, $"foto-{pendingStill}.png"), shot.EncodeToPNG());
                pendingStill = null;
                Destroy(shot);
                frameIndex++;
            }
            Debug.Log($"[Litoral] Demo novedades grabada: {frameIndex} cuadros en {folder}");
            CommandLine.Quit();
        }

        private CharacterInput FollowRoute(CharacterState s)
        {
            if (!BigMap.Route.Active || BigMap.Route.Points.Count < 2) return Look();
            int next = 1;
            while (next < BigMap.Route.Points.Count - 1 &&
                   new Vector2(BigMap.Route.Points[next].X - s.Position.X, BigMap.Route.Points[next].Z - s.Position.Z).magnitude < 2f) next++;
            var p = BigMap.Route.Points[next];
            return GoTo(s, new Vector3(p.X, p.Y, p.Z));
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
            yaw = Mathf.MoveTowardsAngle(yaw, Heading(position, target), 200f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 14f, 10f / FramesPerSecond);
            return Look();
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target, bool walk = false)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 220f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 10f, 10f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Walk = walk;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
