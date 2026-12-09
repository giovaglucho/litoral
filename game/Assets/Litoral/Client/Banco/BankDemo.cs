using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Roles;
using Litoral.Simulation.Banking;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Banking
{
    /// <summary>
    /// Demo grabada del banco (H3.1, ajustada al GDD 3.0). Con "-demo-banco &lt;carpeta&gt;" el jugador llega al Banco
    /// Ribereño como vecino con plata en efectivo, prueba el cajero sin cuenta (no puede), toca E en la ventanilla,
    /// el empleado pregunta si está seguro, confirma con E y paga el costo; la cuenta queda en $ 0 y el cajero no da
    /// nada (se carga lavando). Después se pone el pasamontañas y vuelve a la ventanilla: como ladrón no lo atienden.
    /// Cada frame se guarda como JPG.
    /// </summary>
    public sealed class BankDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 90;
        private const float Arrive = 0.3f;
        private const int StartingCash = 14000;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private BankController bank;
        [SerializeField] private PassMonitor monitor;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 10f;
        private bool finished;

        private sealed class Step
        {
            public string Name;
            public Func<float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool HoldMask;
            public bool HoldUse;
            public Action Begin;
            public bool Begun;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-banco");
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
            Vector3 start = P(9f, -2.0f);
            yaw = Heading(start, P(20f, 3f));
            character.Teleport(start, yaw);
            monitor.Teleport(start);
            character.SetInputSource(this);
            if (CommandLine.Has("-cajero-lleno"))
            {
                // Sesión 19, tarea 3: cuenta con plata y la mochila casi llena (una pila de $ 20.000 y lo demás ocupado).
                bank.State.Account.Open();
                BankSystem.Launder(bank.State, 40000);
                var grid = bank.Bag.Grid;
                bank.Bag.AddCash(20000);
                grid.TryPlace(new Litoral.Simulation.Inventory.LootItem("Notebook", 900, 3, 2, Litoral.Simulation.Inventory.ItemRarity.Uncommon), 1, 0, false);
                grid.TryPlace(new Litoral.Simulation.Inventory.LootItem("Celular usado", 450, 1, 2, Litoral.Simulation.Inventory.ItemRarity.Uncommon), 4, 0, false);
                for (int x = 0; x < 5; x++) grid.TryPlace(new Litoral.Simulation.Inventory.LootItem("Reloj de pulsera", 600, 1, 1, Litoral.Simulation.Inventory.ItemRarity.Uncommon), x, 2, false);
                grid.TryPlace(new Litoral.Simulation.Inventory.LootItem("Encendedor de colección", 300), 0, 1, false);
                BuildFullBagSteps();
            }
            else
            {
                bank.Bag.AddCash(StartingCash);
                BuildSteps();
            }
            StartCoroutine(Record());
        }

        /// <summary>Punto en los ejes del banco (X a lo largo del frente desde la esquina, Z hacia adentro).</summary>
        private Vector3 P(float x, float z) => bank.Frame.TransformPoint(new Vector3(x, 0f, z));

        private void BuildSteps()
        {
            BankState S() => bank.State;
            Vector3 counter = bank.Counters[2].position;
            Vector3 atm = bank.Atms[1].position;
            Vector3 counterLook = counter + bank.Frame.forward * 2f;
            Vector3 atmLook = atm + bank.Frame.right * 1.2f;

            Add("mirar el banco", t => t >= 2.0f, (s, t) => Face(P(20f, 3f)));
            Walk("ir a la puerta", P(20f, -1.8f));
            Walk("entrar", P(20f, 1.6f));
            Walk("ir al vestíbulo de cajeros", P(24.5f, 2.4f));
            Walk("ponerse frente al cajero", atm);
            Add("probar el cajero sin cuenta", t => t >= 1.2f, (s, t) => Face(atmLook), holdUse: true);
            Add("leer", t => t >= 2.6f, (s, t) => Face(atmLook));
            Walk("cruzar el salón", P(22.5f, 6.2f));
            Walk("ir a la ventanilla 3", counter);
            Add("mirar al empleado", t => t >= 1.5f, (s, t) => Face(counterLook));
            Add("tocar E: pide la cuenta", t => t >= 0.1f, (s, t) => Face(counterLook), begin: bank.Press);
            Add("leer la pregunta", t => t >= 3.0f, (s, t) => Face(counterLook));
            Add("tocar E: confirma", t => S().Account.IsOpen || t > 2f, (s, t) => Face(counterLook), begin: bank.Press);
            Add("ver la cuenta en cero", t => t >= 3.5f, (s, t) => Face(counterLook));
            Walk("volver al vestíbulo", P(24.5f, 4.6f));
            Walk("ponerse frente al cajero", atm);
            Add("el cajero no da nada (cuenta en cero)", t => t >= 1.2f, (s, t) => Face(atmLook), holdUse: true);
            Add("leer", t => t >= 3.0f, (s, t) => Face(atmLook));
            Add("ponerse el pasamontañas", t => roles.Role.IsRobber || t > 5f, (s, t) => Face(atmLook), holdMask: true);
            Walk("volver al salón", P(23f, 6.2f));
            Walk("frente a la ventanilla", counter);
            Add("tocar E como ladrón", t => t >= 0.1f, (s, t) => Face(counterLook), begin: bank.Press);
            Add("como ladrón no lo atienden", t => t >= 3.5f, (s, t) => Face(counterLook));
            Add("final", t => t >= 1.5f, (s, t) => Face(counterLook));
        }

        /// <summary>"-cajero-lleno": el cajero da $ 5.000 (completan la pila de $ 25.000) y después no da más: no entra.</summary>
        private void BuildFullBagSteps()
        {
            Vector3 atm = bank.Atms[1].position;
            Vector3 atmLook = atm + bank.Frame.right * 1.2f;
            Add("mirar el banco", t => t >= 1.0f, (s, t) => Face(P(20f, 3f)));
            Walk("ir a la puerta", P(20f, -1.8f));
            Walk("entrar", P(20f, 1.6f));
            Walk("ir al vestíbulo de cajeros", P(24.5f, 2.4f));
            Walk("ponerse frente al cajero", atm);
            Add("mirar el cajero", t => t >= 1.2f, (s, t) => Face(atmLook));
            Add("extraer: completa la pila de $ 25.000", t => bank.State.LastWithdrawn > 0 || t > 6f, (s, t) => Face(atmLook), holdUse: true);
            Add("soltar", t => t >= 2.4f, (s, t) => Face(atmLook));
            Add("extraer otra vez: no entra", t => t >= 1.2f, (s, t) => Face(atmLook), holdUse: true);
            Add("leer", t => t >= 3.6f, (s, t) => Face(atmLook));
            Add("final", t => t >= 1.0f, (s, t) => Face(atmLook));
        }

        private void Walk(string name, Vector3 target) =>
            Add(name, t => Reached(character.State, target) || t > 20f, (s, t) => GoTo(s, target));

        private void Add(string name, Func<float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool holdMask = false, bool holdUse = false, Action begin = null) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask, HoldUse = holdUse, Begin = begin });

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
            bank.HoldOverride = step.HoldUse;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(stepTime))
            {
                Debug.Log($"[Litoral] Demo banco: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s " +
                    $"(cuenta {(bank.State.Account.IsOpen ? bank.State.Account.Balance.ToString() : "no")}, efectivo {bank.Bag.Cash})");
                stepIndex++;
                stepTime = 0f;
                roles.ForceHoldMask = false;
                bank.HoldOverride = false;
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
            Debug.Log($"[Litoral] Demo del banco grabada: {frameIndex} cuadros en {folder}");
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
            yaw = Mathf.MoveTowardsAngle(yaw, Heading(position, target), 200f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 12f, 10f / FramesPerSecond);
            return Look();
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 260f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 10f, 10f / FramesPerSecond);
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
