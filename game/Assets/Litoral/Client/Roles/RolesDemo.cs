using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Roles
{
    /// <summary>
    /// Demo grabada de los roles. Con "-demo-roles &lt;carpeta&gt;" el jugador cruza el Puente hacia la Ciudad
    /// (vecino), se pone el pasamontañas (ladrón), se lo saca (sigue siendo ladrón) y vuelve a salir por el Puente
    /// (deja de serlo). Cada frame se guarda como JPG y al final se cierra.
    /// </summary>
    public sealed class RolesDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 60;
        private const float Arrive = 0.6f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private Vector3 start = new Vector3(592f, 8f, 401f);
        [SerializeField] private Vector3 inCity = new Vector3(530f, 0f, 401f);

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private int stepIndex;
        private float stepTime;
        private float yaw = 270f;
        private float pitch = 6f;
        private bool finished;

        private sealed class Step
        {
            public string Name;
            public Func<CharacterState, float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
            public bool HoldMask;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-roles");
            if (folder == null)
            {
                enabled = false;
                return;
            }

            Directory.CreateDirectory(folder);
            Time.captureFramerate = FramesPerSecond;
            QualitySettings.vSyncCount = 0;
            shoulderCamera.ExternalControl = true;
            BuildSteps();
        }

        private void Start()
        {
            character.Teleport(start, 270f);
            character.SetInputSource(this);
            StartCoroutine(Record());
        }

        private void BuildSteps()
        {
            var back = new Vector3(start.x, 0f, start.z);
            Add("quieto en el Cordón", (s, t) => t >= 1.5f, (s, t) => Look());
            Add("cruzar el Paso", (s, t) => Reached(s, inCity), (s, t) => GoTo(s, inCity, sprint: true));
            Add("leer el aviso", (s, t) => t >= 2.5f, (s, t) => Look());
            Add("darse vuelta la cámara", (s, t) => t >= 1.4f, (s, t) => Turn(90f));
            Add("ponerse el pasamontañas", (s, t) => roles.Role.MaskOn || t > 5f, (s, t) => Turn(90f), holdMask: true);
            Add("soltar", (s, t) => t >= 3.2f, (s, t) => Turn(90f));
            Add("sacárselo", (s, t) => !roles.Role.MaskOn || t > 5f, (s, t) => Turn(90f), holdMask: true);
            Add("seguir siendo ladrón", (s, t) => t >= 3.2f, (s, t) => Turn(90f));
            Add("salir por el Paso", (s, t) => Reached(s, back), (s, t) => GoTo(s, back, sprint: true));
            Add("final", (s, t) => t >= 3.5f, (s, t) => Look());
        }

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool holdMask = false) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return Look();

            Step step = steps[stepIndex];
            roles.ForceHoldMask = step.HoldMask;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo roles: terminó \"{step.Name}\" en {state.Position} a los {Time.frameCount / (float)FramesPerSecond:0.0} s, rol {roles.Role?.Role}");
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
            Debug.Log($"[Litoral] Demo de roles grabada: {frame} cuadros en {folder}");
            CommandLine.Quit();
        }

        private static bool Reached(CharacterState s, Vector3 target)
        {
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            return dx * dx + dz * dz <= Arrive * Arrive;
        }

        private CharacterInput Turn(float heading)
        {
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 160f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 2f, 6f / FramesPerSecond);
            return Look();
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target, bool sprint = false)
        {
            float heading = Mathf.Atan2(target.x - s.Position.X, target.z - s.Position.Z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 220f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 6f, 6f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float scale = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 1.5f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Sprint = sprint;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
