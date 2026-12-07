using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Robo
{
    /// <summary>
    /// Demo grabada del robo. Con "-demo-robo &lt;carpeta&gt;" el ladrÃ³n hace el golpe solo: entra al kiosco
    /// sin tocar el panel (arranca la cuenta regresiva), apunta al empleado, abre la caja, sale, espera
    /// a ver llegar al policÃ­a y se escapa por la calle. Cada frame se guarda como JPG y al final se cierra.
    /// </summary>
    public sealed class RobberyDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 90;
        private const float Arrive = 0.3f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private RobberyController controller;
        [SerializeField] private RobberyHud hud;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private int stepIndex;
        private float stepTime;
        private float yaw = 90f;
        private float pitch = 8f;
        private bool finished;

        private sealed class Step
        {
            public string Name;
            public Func<CharacterState, float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool Interact;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-robo");
            if (folder == null)
            {
                enabled = false;
                return;
            }

            Directory.CreateDirectory(folder);
            Time.captureFramerate = FramesPerSecond;
            QualitySettings.vSyncCount = 0;
            shoulderCamera.ExternalControl = true;
            character.SetInputSource(this);
            BuildSteps();
            StartCoroutine(Record());
        }

        private void BuildSteps()
        {
            var door = new Vector3(50f, 0f, 6.6f);
            var inside = new Vector3(50f, 0f, 8.7f);
            var register = new Vector3(50.6f, 0f, 10.05f);
            var employee = new Vector3(49.4f, 0f, 12f);
            var outside = new Vector3(50.3f, 0f, 5.6f);
            var street = new Vector3(4f, 0f, 0.5f);

            Add("quieto", (s, t) => t >= 1f, (s, t) => Look());
            Add("ir a la puerta", (s, t) => Reached(s, door), (s, t) => GoTo(s, door));
            Add("entrar apuntando", (s, t) => Reached(s, inside), (s, t) => GoTo(s, inside, aimAt: employee));
            Add("controlar al empleado", (s, t) => controller.State.Employee != EmployeeState.Calm || t > 3f,
                (s, t) => Aim(s, employee));
            Add("ir a la caja", (s, t) => Reached(s, register), (s, t) => GoTo(s, register, aimAt: employee, walk: true));
            Add("frenar", (s, t) => t >= 0.6f, (s, t) => Aim(s, employee));
            Add("abrir la caja", (s, t) => controller.State.Register.Done || t > 9f, (s, t) => Aim(s, employee), interact: true);
            Add("salir", (s, t) => Reached(s, inside), (s, t) => GoTo(s, inside));
            Add("a la vereda", (s, t) => Reached(s, outside), (s, t) => GoTo(s, outside));
            Add("esperar a la policÃ­a", (s, t) => controller.State.Police == PoliceState.OnScene || t > 40f,
                (s, t) => Watch(90f, t));
            Add("verla llegar", (s, t) => t >= 2.4f, (s, t) => Watch(90f, t));
            Add("escapar", (s, t) => controller.State.Outcome != RobberyOutcome.InProgress || Reached(s, street, 1f),
                (s, t) => GoTo(s, street, sprint: true));
            Add("final", (s, t) => t >= 2.5f, (s, t) => Look());
        }

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool interact = false) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, Interact = interact });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return Look();

            Step step = steps[stepIndex];
            controller.InteractOverride = step.Interact;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo robo: terminÃ³ \"{step.Name}\" en {state.Position} a los {Time.frameCount / (float)FramesPerSecond:0.0} s");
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
            int frame = 0;
            while (!finished && frame < MaxFrames)
            {
                yield return new WaitForEndOfFrame();
                if (Time.frameCount < WarmupFrames) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frame:D5}.jpg"), shot.EncodeToJPG(90));
                Destroy(shot);
                frame++;
            }
            Debug.Log($"[Litoral] Demo del robo grabada: {frame} cuadros en {folder}");
            CommandLine.Quit();
        }

        private static bool Reached(CharacterState s, Vector3 target, float radius = Arrive)
        {
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            return dx * dx + dz * dz <= radius * radius;
        }

        private static float HeadingTo(CharacterState s, Vector3 target) =>
            Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;

        /// <summary>Gira la cÃ¡mara de a poco hacia un rumbo (como harÃ­a el mouse).</summary>
        private void TurnTowards(float heading, float degreesPerSecond = 220f) =>
            yaw = Mathf.MoveTowardsAngle(yaw, heading, degreesPerSecond / FramesPerSecond);

        private CharacterInput GoTo(CharacterState s, Vector3 target, Vector3? aimAt = null, bool sprint = false,
            bool walk = false)
        {
            float heading = HeadingTo(s, target);
            TurnTowards(aimAt.HasValue ? HeadingTo(s, aimAt.Value) : heading);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Sprint = sprint;
            input.Walk = walk;
            input.Aim = aimAt.HasValue;
            return input;
        }

        private CharacterInput Aim(CharacterState s, Vector3 target)
        {
            TurnTowards(HeadingTo(s, target));
            CharacterInput input = Look();
            input.Aim = true;
            return input;
        }

        private CharacterInput Watch(float heading, float t)
        {
            TurnTowards(heading, 120f);
            return Look();
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
