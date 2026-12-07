using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Demo grabada de la prueba de movimiento. Con "-demo &lt;carpeta&gt;" en la línea de comandos,
    /// el personaje recorre la pista solo (trota, se agacha, salta, corre, apunta) y cada frame
    /// se guarda como JPG en la carpeta; al terminar, el juego se cierra. Un script arma el video.
    /// </summary>
    public sealed class MovementDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 60;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private MovementTestHud hud;

        [Header("Pista (metros en Z)")]
        [SerializeField] private float crouchAtZ = 8.5f;
        [SerializeField] private float standAtZ = 18.5f;
        [SerializeField] private float jumpAtZ = 23.1f;
        [SerializeField] private float sprintAtZ = 28f;
        [SerializeField] private float stopAtZ = 50f;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 8f;
        private bool finished;

        private sealed class Step
        {
            public string Name;
            public Func<CharacterState, float, bool> Done;
            public Func<CharacterState, float, CharacterInput> Input;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo");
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
            hud.Hidden = true;
            BuildSteps();
            StartCoroutine(Record());
        }

        private void BuildSteps()
        {
            Add("quieto", (s, t) => t >= 1.2f, (s, t) => Look());
            Add("trotar", (s, t) => s.Position.Z >= crouchAtZ, (s, t) => Move(forward: 1f));
            Add("agacharse", (s, t) => true, (s, t) => Press(crouch: true));
            Add("pasar agachado", (s, t) => s.Position.Z >= standAtZ, (s, t) => Move(forward: 1f));
            Add("pararse", (s, t) => true, (s, t) => Press(crouch: true));
            Add("trotar a la valla", (s, t) => s.Position.Z >= jumpAtZ, (s, t) => Move(forward: 1f));
            Add("saltar", (s, t) => true, (s, t) => Move(forward: 1f, jump: true));
            Add("seguir", (s, t) => s.Position.Z >= sprintAtZ, (s, t) => Move(forward: 1f));
            Add("correr", (s, t) => s.Position.Z >= stopAtZ, (s, t) => Move(forward: 1f, sprint: true));
            Add("frenar", (s, t) => t >= 1f, (s, t) => Look());
            Add("apuntar a la derecha", (s, t) => t >= 1.4f, (s, t) => Move(right: 1f, aim: true));
            Add("apuntar a la izquierda", (s, t) => t >= 1.4f, (s, t) => Move(right: -1f, aim: true));
            Add("cambiar de hombro", (s, t) => true, (s, t) => { shoulderCamera.SwapShoulder(); return Move(aim: true); });
            Add("apuntar para atrás", (s, t) => t >= 1.2f, (s, t) => Move(forward: -1f, aim: true));
            Add("girar la cámara", (s, t) => t >= 1.6f, (s, t) =>
            {
                yaw = Mathf.Lerp(0f, 180f, Mathf.SmoothStep(0f, 1f, t / 1.6f));
                return Look();
            });
            Add("caminar de vuelta", (s, t) => t >= 2f, (s, t) => Move(forward: 1f, walk: true));
            Add("trotar de vuelta", (s, t) => t >= 1.5f, (s, t) => Move(forward: 1f));
            Add("final", (s, t) => t >= 1f, (s, t) => Look());
        }

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input) =>
            steps.Add(new Step { Name = name, Done = done, Input = input });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return Look();

            Step step = steps[stepIndex];
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo: terminó \"{step.Name}\" en {state.Position} a los {Time.frameCount / (float)FramesPerSecond:0.0} s");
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
            Debug.Log($"[Litoral] Demo grabada: {frame} cuadros en {folder}");
            CommandLine.Quit();
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };

        private CharacterInput Press(bool crouch = false, bool jump = false)
        {
            CharacterInput input = Look();
            input.CrouchPressed = crouch;
            input.JumpPressed = jump;
            return input;
        }

        private CharacterInput Move(float forward = 0f, float right = 0f, bool sprint = false, bool walk = false,
            bool aim = false, bool jump = false)
        {
            CharacterInput input = Look();
            input.MoveForward = forward;
            input.MoveRight = right;
            input.Sprint = sprint;
            input.Walk = walk;
            input.Aim = aim;
            input.JumpPressed = jump;
            return input;
        }
    }
}
