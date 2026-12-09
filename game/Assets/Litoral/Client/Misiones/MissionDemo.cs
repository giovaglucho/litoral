using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Banking;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Parador;
using Litoral.Client.Roles;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Missions
{
    /// <summary>
    /// Demo grabada de "Vida nueva" (H3.2 parte C). Con "-demo-mision &lt;carpeta&gt; -mision" arranca en el Parador, le habla a
    /// Cacho, sale por la ruta a la Ciudad y entra por el Puente; un corte lo deja frente al kiosco, donde se pone el
    /// pasamontañas, abre una vitrina en silencio y pasa dos celulares y unos auriculares a la mochila; camina hasta el furgón,
    /// le vende al reducidor y junta la plata; otro corte lo deja en el Puente, sale de la Ciudad y elige el Parador.
    /// Allá se completa la misión y le guarda la plata a Cacho en el escondite. Los cortes se ven en pantalla. Cada frame se guarda como JPG.
    /// </summary>
    public sealed class MissionDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 240;
        private const float Arrive = 0.35f;
        private const float CutSeconds = 2.2f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private ParadorController parador;
        [SerializeField] private BankController bank;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private ShopSite site;
        [SerializeField] private Barrio.PassMonitor monitor;
        [SerializeField] private InventoryUi inventory;
        [SerializeField] private FenceController fence;
        [SerializeField] private MissionController mission;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private Transform frame;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 8f;
        private bool finished;
        private string cutText;
        private float cutStart = -100f;

        private sealed class Step
        {
            public string Name;
            public Func<CharacterState, float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool HoldMask;
            public int Option = -1;
            public Action Begin;
            public bool Begun;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-mision");
            if (folder == null)
            {
                enabled = false;
                return;
            }
            Directory.CreateDirectory(folder);
            Time.captureFramerate = FramesPerSecond;
            QualitySettings.vSyncCount = 0;
            shoulderCamera.ExternalControl = true;
            frame = site.transform.parent;
        }

        private void Start()
        {
            character.SetInputSource(this);
            yaw = character.State.FacingYaw;
            bank.State.Account.Open(); // la cuenta se abre en el banco como vecino (demo -Banco); acá ya viene abierta
            BuildSteps();
            StartCoroutine(Record());
        }

        /// <summary>Punto del Parador en metros desde la esquina sudoeste del predio.</summary>
        private Vector3 P(float x, float z) => parador.OriginPosition + new Vector3(x, 0f, z);

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro).</summary>
        private Vector3 K(float x, float y) => frame.TransformPoint(new Vector3(x, 0f, y));

        private float Now => Time.frameCount / (float)FramesPerSecond;

        private void BuildSteps()
        {
            Vector3 cacho = parador.CachoPosition + Vector3.forward * 2f;
            HeistState S() => heist.State;
            GridInventory Bag() => heist.Bag.Grid;
            GridInventory Shelf(int fixture) => S().Fixtures[fixture].Contents;
            GridInventory Offer() => fence.State.Offer;
            Vector3 cashier = site.Employees[0].Spot.position;
            Vector3 inCity = parador.CityArrivalPosition + parador.CityArrivalForward * 22f;

            // 1. Cacho
            Add("mirar la misión", (s, t) => t >= 3.5f, (s, t) => Face(P(48f, 32f)));
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            Walk("ir a la barra", parador.CachoPosition);
            Add("mirar a Cacho", (s, t) => t >= 1.6f, (s, t) => Face(cacho));
            Add("hablar (E)", (s, t) => t >= 8.0f, (s, t) => Face(cacho), () => parador.OpenWindow(ParadorController.Window.Talk));
            Add("dale", (s, t) => t >= 0.5f, (s, t) => Face(cacho), () => ParadorHud.Highlight = "dale");
            Add("cerrar", (s, t) => t >= 1.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = null; parador.CloseWindow(); });

            // 2. A la Ciudad por la ruta
            Walk("salir del bar", P(45.2f, 32.2f));
            Walk("a la galería", P(45.2f, 25.5f));
            Walk("a la playa", P(45.2f, 22f));
            Walk("rodear el surtidor", P(30f, 20f));
            Walk("hacia el arco", P(20f, 3f));
            Walk("salir a la ruta", P(20f, -7.5f));
            Add("¿a dónde vas?", (s, t) => t >= 1.8f, (s, t) => Face(P(60f, -8f)));
            Add("viajar a la Ciudad (1)", (s, t) => !parador.Travel.Active && t > 0.2f, (s, t) => Look(),
                () => parador.StartTravel(TravelDestination.Ciudad));
            Add("mirar la Ciudad", (s, t) => t >= 2.6f, (s, t) => Face(parador.CityArrivalPosition + parador.CityArrivalForward * 40f),
                () => yaw = character.State.FacingYaw);
            Walk("entrar a la Ciudad por el Puente", inCity);
            Pause(1.0f);

            // 3-4. El kiosco
            Vector3 kiosk = K(-7f, -1.6f);
            Cut("UN RATO DESPUÉS · FRENTE AL KIOSCO DE LA PEATONAL", kiosk, Heading(kiosk, K(5.2f, 0f)));
            Add("mirar el kiosco", (s, t) => t >= 1.6f, (s, t) => Face(K(5.2f, 0f)));
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(K(5.2f, 0f)), holdMask: true);
            Pause(1.2f);
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", K(5.4f, 2.2f));
            Add("apuntar al cliente que huye",
                (s, t) => S().Customers[1].State == CustomerState.Down || S().Customers[1].State == CustomerState.Gone || t > 3f,
                (s, t) => Aim(heist.State.Customers[1].Body.Position.ToUnity()));
            Add("apuntar al cajero", (s, t) => S().Employees[0].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(cashier));
            Walk("ir a la vitrina", site.Fixtures[1].Stand.position, aim: cashier);
            Add("forzar la cerradura", (s, t) => S().Fixtures[1].Opened || t > 9f, (s, t) => Face(K(0.5f, 2.0f)), option: 1);
            Pause(0.6f);
            MoveItem("celular a la mochila", () => Shelf(1), "Celular usado", Bag, 0, 0);
            Pause(1.4f);
            MoveItem("otro celular", () => Shelf(1), "Celular usado", Bag, 1, 0);
            MoveItem("auriculares", () => Shelf(1), "Auriculares inalámbricos", Bag, 2, 0);
            Pause(0.6f);
            Press("cerrar la vitrina", "Cerrar");
            Walk("a la puerta", site.FrontDoorInside.position, sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);

            // 5-6. El reducidor
            Vector3 corner = K(48f, -6.5f);
            Walk("por la vereda hasta la esquina", corner, sprint: true);
            Walk("por la calle hasta el furgón", new Vector3(corner.x, 0f, fence.CounterPosition.z - 2.5f), sprint: true);
            Walk("ponerse frente a la mesa", fence.CounterPosition);
            Add("mirar al reducidor", (s, t) => t >= 0.8f, (s, t) => Face(fence.VanPosition));
            Add("abrir la venta (E)", (s, t) => fence.State.Trading || t > 2f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.OpenOverride = true);
            Pause(0.6f);
            MoveItem("ofrecer un celular", Bag, "Celular usado", Offer, 0, 0);
            MoveItem("ofrecer el otro", Bag, "Celular usado", Offer, 1, 0);
            MoveItem("ofrecer los auriculares", Bag, "Auriculares inalámbricos", Offer, 2, 0);
            Pause(0.8f);
            Press("vender", "Vender");
            Pause(0.8f);
            Press("cerrar la venta", "Cerrar");
            Add("ver la plata sobre la mesa", (s, t) => t >= 1.4f, (s, t) => Face(fence.VanPosition));
            Add("juntar la plata (E)", (s, t) => fence.State.TableCash == 0 || t > 8f, (s, t) => Face(fence.VanPosition),
                begin: () => fence.CollectOverride = true);
            Add("ver la tilde", (s, t) => t >= 2.4f, (s, t) => Face(fence.VanPosition), begin: () => fence.CollectOverride = false);

            // 7. De vuelta al Parador
            Cut("UN RATO DESPUÉS · EN EL PUENTE, SALIENDO DE LA CIUDAD", inCity,
                Heading(inCity, parador.CityArrivalPosition));
            Walk("salir de la Ciudad", parador.CityArrivalPosition + parador.CityArrivalForward * 3f);
            Add("¿a dónde vas?", (s, t) => t >= 2.2f, (s, t) => Face(parador.CityArrivalPosition - parador.CityArrivalForward * 30f));
            Add("viajar al Parador (1)", (s, t) => !parador.Travel.Active && t > 0.2f, (s, t) => Look(),
                () => parador.StartTravel(TravelDestination.Parador));
            Add("misión completada", (s, t) => t >= 4.5f, (s, t) => Face(P(48f, 32f)), () => yaw = character.State.FacingYaw);
            Walk("cruzar la playa", P(30f, 20f));
            Walk("frente a la puerta", P(45.2f, 22f));
            Walk("llegar a la galería", P(45.2f, 27.6f));
            Walk("entrar al bar", P(45.2f, 32.2f));
            Walk("ir a la barra", parador.CachoPosition);
            Add("hablar (E)", (s, t) => t >= 5.0f, (s, t) => Face(cacho), () => parador.OpenWindow(ParadorController.Window.Talk));
            Add("dale", (s, t) => t >= 0.5f, (s, t) => Face(cacho), () => ParadorHud.Highlight = "dale");
            Add("cerrar", (s, t) => t >= 0.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = null; parador.CloseWindow(); });
            Add("rueda: escondite", (s, t) => t >= 0.9f, (s, t) => Face(cacho), () => parador.Select(ParadorController.CachoOption.Stash));
            Add("abrir el escondite (E)", (s, t) => t >= 1.2f, (s, t) => Face(cacho), () => parador.OpenWindow(ParadorController.Window.Stash));
            Add("guardar todo", (s, t) => t >= 3.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "guardar"; parador.SetAmount(parador.MaxAmount); parador.Deposit(); });
            Add("cerrar", (s, t) => t >= 0.6f, (s, t) => Face(cacho), () => { ParadorHud.Highlight = "cerrar"; parador.CloseWindow(); });
            Add("final", (s, t) => t >= 2.5f, (s, t) => Face(cacho), () => ParadorHud.Highlight = null);
        }

        /// <summary>Corte a negro con un cartel: lleva al jugador a otro lugar de la Ciudad (se ve que es un salto).</summary>
        private void Cut(string text, Vector3 position, float heading)
        {
            bool moved = false;
            Add("corte: " + text.ToLowerInvariant(), (s, t) => t >= CutSeconds, (s, t) =>
            {
                if (!moved && t >= CutSeconds * 0.4f)
                {
                    moved = true;
                    character.Teleport(position, heading);
                    monitor.Teleport(position);
                    yaw = heading;
                }
                return Look();
            }, begin: () =>
            {
                cutText = text;
                cutStart = Now;
            });
        }

        private void OnGUI()
        {
            float since = Now - cutStart;
            if (since < 0f || since > CutSeconds) return;
            float alpha = Mathf.Clamp01(since / 0.5f) * Mathf.Clamp01((CutSeconds - since) / 0.5f);
            GUI.depth = -100;
            HudKit.Begin();
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudKit.Fill(new Rect(0f, 0f, HudKit.W, HudKit.H), new Color(0.03f, 0.03f, 0.04f, 1f));
            HudKit.Label(new Rect(0f, HudKit.H / 2f - 20f, HudKit.W, 40f), cutText, HudKit.Text(28, true, true, TextAnchor.MiddleCenter), HudKit.Cream);
            HudKit.Label(new Rect(0f, HudKit.H / 2f + 24f, HudKit.W, 24f), "(corte de la demo: el camino se saltea)",
                HudKit.Text(16, false, true, TextAnchor.MiddleCenter), HudKit.CreamDim);
            GUI.color = previous;
        }

        // ------------------------------------------------------------------ pasos

        private void Pause(float seconds) => Add("pausa", (s, t) => t >= seconds, (s, t) => Look());

        private void MoveItem(string name, Func<GridInventory> from, string item, Func<GridInventory> to, int x, int y)
        {
            WaitInventory();
            Add(name, (s, t) => t >= 0.2f && !inventory.DemoBusy, (s, t) => Look(), begin: () =>
            {
                GridInventory grid = from();
                GridItem found = null;
                if (grid != null)
                {
                    foreach (GridItem candidate in grid.Items)
                    {
                        if (candidate.Item.Name == item)
                        {
                            found = candidate;
                            break;
                        }
                    }
                }
                if (found != null) inventory.DemoMove(grid, found, to(), x, y, false, 1.0f);
                else Debug.LogWarning("[Litoral] Demo misión: no encontré " + item);
            });
        }

        private void Press(string name, string button)
        {
            WaitInventory();
            Add(name, (s, t) => t >= 0.2f && !inventory.DemoBusy, (s, t) => Look(), begin: () => inventory.DemoPress(button));
        }

        private void WaitInventory() => Add("esperar", (s, t) => t >= 0.1f && !inventory.DemoBusy, (s, t) => Look());

        private void Walk(string name, Vector3 target, bool sprint = false, Vector3? aim = null) =>
            Add(name, (s, t) => Reached(s, target) || t > 25f, (s, t) => GoTo(s, target, sprint, aim));

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input,
            Action begin = null, bool holdMask = false, int option = -1) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask, Option = option, Begin = begin });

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
            heist.HeldOverride = step.Option;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo misión: terminó \"{step.Name}\" a los {Now:0.0} s " +
                    $"(paso {mission.State.Step}/{mission.StepCount}, mochila {heist.Bag.Grid.Items.Count}, efectivo {heist.Bag.Cash}, " +
                    $"cuenta {bank.State.Account.Balance})");
                stepIndex++;
                stepTime = 0f;
                roles.ForceHoldMask = false;
                heist.HeldOverride = -1;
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
            Debug.Log($"[Litoral] Demo de la misión grabada: {frameIndex} cuadros en {folder}; " +
                $"misión {(mission.State.Completed ? "completada" : "paso " + mission.State.Step)}, cuenta {bank.State.Account.Balance}");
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
            yaw = Mathf.MoveTowardsAngle(yaw, Heading(position, target), 180f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 9f, 10f / FramesPerSecond);
            return Look();
        }

        private CharacterInput Aim(Vector3 target)
        {
            CharacterInput input = Face(target);
            input.Aim = true;
            return input;
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target, bool sprint, Vector3? aim)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            if (aim.HasValue) Face(aim.Value);
            else yaw = Mathf.MoveTowardsAngle(yaw, heading, 240f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 8f, 10f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Sprint = sprint;
            input.Aim = aim.HasValue;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
