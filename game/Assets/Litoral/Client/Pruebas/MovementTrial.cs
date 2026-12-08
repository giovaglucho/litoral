using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Pruebas de movimiento medidas en el juego (MB.3). Con "-prueba-movimiento &lt;carpeta&gt;": en una calle recta del
    /// barrio el personaje trota, frena, corre (adelante, de costado y para atrás), se agacha, arranca dándose vuelta,
    /// da la vuelta de golpe y salta quieto y corriendo. Cada tick se anota la posición; al final se escribe
    /// medicion.json con los valores medidos, y cada cuadro se guarda como JPG para el video.
    /// </summary>
    public sealed class MovementTrial : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 40;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PassMonitor monitor;

        /// <summary>Calle recta y despejada (z = 187,5, entre x 97,5 y 187,5), mirando al este.</summary>
        [SerializeField] private Vector3 start = new Vector3(112f, 0f, 187.5f);

        private sealed class Trial
        {
            public string Key, Title, Detail;
            public float Seconds;
            public float CharacterYaw = 90f, CameraYaw = 90f;
            public Func<float, CharacterInput> Input;
            public readonly List<Sample> Samples = new List<Sample>();
        }

        private struct Sample
        {
            public float T;
            public Vector3 Position;
            public float Speed;
            public bool Grounded;
            public bool Jumped, Landed;
        }

        private readonly List<Trial> trials = new List<Trial>();
        private string folder;
        private int index = -1;
        private int trialTick;
        private float trialTime => trialTick / 30f;
        private bool finished;
        private float shownSpeed;

        private void Awake()
        {
            folder = CommandLine.Get("-prueba-movimiento");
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
            BuildTrials();
            StartCoroutine(Record());
        }

        private static CharacterInput Move(float right, float forward, bool sprint = false) =>
            new CharacterInput { MoveRight = right, MoveForward = forward, Sprint = sprint };

        private void BuildTrials()
        {
            Add("trote", "Trote", "W 3 s y soltar: velocidad, arranque y frenada", 4.2f, t => t < 3f ? Move(0, 1) : default);
            Add("correr", "Correr hacia adelante", "Shift + W 3 s y soltar", 4.2f, t => t < 3f ? Move(0, 1, true) : default);
            Add("costado", "Correr de costado", "Shift + D 3 s (la cámara mira al norte)", 3.6f, t => t < 3f ? Move(1, 0, true) : default, cameraYaw: 0f);
            Add("atras", "Para atrás, hacia la cámara", "Shift + S 3 s (la cámara mira al oeste)", 3.6f, t => t < 3f ? Move(0, -1, true) : default, cameraYaw: 270f);
            Add("agachado", "Agachado", "C y W 3 s", 4.4f, t =>
            {
                var input = t < 3.4f && t >= 0.4f ? Move(0, 1) : default;
                input.CrouchPressed = t < 0.01f || (t > 3.59f && t < 3.61f);
                return input;
            });
            Add("vuelta", "Arrancar dándose vuelta", "De espaldas al este, W hacia el este 2 s", 2.6f, t => t < 2f ? Move(0, 1) : default, characterYaw: 270f);
            Add("reversa", "Dar la vuelta de golpe", "W 1,5 s y S 1,5 s", 3.4f, t => t < 1.5f ? Move(0, 1) : t < 3f ? Move(0, -1) : default);
            Add("salto", "Salto quieto", "Espacio", 2f, t => new CharacterInput { JumpPressed = t > 0.49f && t < 0.51f });
            Add("salto-corriendo", "Salto corriendo", "Shift + W y Espacio a los 1,5 s", 3.2f, t =>
            {
                var input = t < 2.6f ? Move(0, 1, true) : default;
                input.JumpPressed = t > 1.49f && t < 1.51f;
                return input;
            });
        }

        private void Add(string key, string title, string detail, float seconds, Func<float, CharacterInput> input,
            float characterYaw = 90f, float cameraYaw = 90f)
        {
            trials.Add(new Trial
            {
                Key = key, Title = title, Detail = detail, Seconds = seconds, Input = input,
                CharacterYaw = characterYaw, CameraYaw = cameraYaw,
            });
        }

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return new CharacterInput { LookYaw = 90f };
            if (index < 0 || trialTime >= trials[index].Seconds + 0.6f)
            {
                index++;
                if (index >= trials.Count)
                {
                    finished = true;
                    Write();
                    return new CharacterInput { LookYaw = 90f };
                }
                Trial next = trials[index];
                character.Teleport(start, next.CharacterYaw);
                monitor.Teleport(start);
                trialTick = 0;
                return new CharacterInput { LookYaw = next.CameraYaw };
            }

            Trial trial = trials[index];
            if (true)
            {
                trial.Samples.Add(new Sample
                {
                    T = trialTime,
                    Position = state.Position.ToUnity(),
                    Speed = state.HorizontalSpeed,
                    Grounded = state.Grounded,
                    Jumped = state.JustJumped,
                    Landed = state.JustLanded,
                });
            }
            CharacterInput input = trialTime <= trial.Seconds ? trial.Input(trialTime) : default;
            input.LookYaw = trial.CameraYaw;
            trialTick++;
            return input;
        }

        private void LateUpdate()
        {
            if (index < 0 || index >= trials.Count) return;
            shoulderCamera.Yaw = trials[index].CameraYaw;
            shoulderCamera.Pitch = 10f;
            shownSpeed = Mathf.Lerp(shownSpeed, character.State.HorizontalSpeed, 0.3f);
        }

        private void OnGUI()
        {
            if (index < 0 || index >= trials.Count) return;
            HudKit.Begin();
            Trial trial = trials[index];
            var rect = new Rect(HudKit.W / 2f - 260f, 190f, 520f, 92f);
            HudKit.Panel(rect, HudKit.InkSolid, 12);
            HudKit.Label(new Rect(rect.x, rect.y + 10f, rect.width, 30f), $"{index + 1} · {trial.Title}", HudKit.Text(24, true, false, TextAnchor.MiddleCenter), HudKit.Cream);
            HudKit.Label(new Rect(rect.x, rect.y + 40f, rect.width, 20f), trial.Detail, HudKit.Text(14, false, true, TextAnchor.MiddleCenter), HudKit.CreamDim);
            HudKit.Label(new Rect(rect.x, rect.y + 62f, rect.width, 22f), $"{shownSpeed.ToString("0.0", CultureInfo.GetCultureInfo("es-AR"))} m/s",
                HudKit.Text(18, true, false, TextAnchor.MiddleCenter), HudKit.Orange);
        }

        // ------------------------------------------------------------------ medición

        private static float Plateau(Trial trial, float from, float to)
        {
            float sum = 0f;
            int count = 0;
            foreach (Sample s in trial.Samples)
            {
                if (s.T >= from && s.T <= to) { sum += s.Speed; count++; }
            }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Segundos desde <paramref name="from"/> hasta llegar al 90 % de <paramref name="target"/>.</summary>
        private static float TimeToReach(Trial trial, float from, float target)
        {
            foreach (Sample s in trial.Samples)
            {
                if (s.T >= from && s.Speed >= 0.9f * target) return s.T - from;
            }
            return float.NaN;
        }

        private static float TimeToStop(Trial trial, float from)
        {
            foreach (Sample s in trial.Samples)
            {
                if (s.T >= from && s.Speed < 0.1f) return s.T - from;
            }
            return float.NaN;
        }

        /// <summary>Desde que aprieta S hasta ir al 90 % del trote en la dirección contraria (hacia el oeste).</summary>
        private static float TimeToReverse(Trial trial, float from, float target)
        {
            for (int i = 1; i < trial.Samples.Count; i++)
            {
                Sample s = trial.Samples[i], p = trial.Samples[i - 1];
                if (s.T < from) continue;
                float vx = (s.Position.x - p.Position.x) / (s.T - p.T);
                if (-vx >= 0.9f * target) return s.T - from;
            }
            return float.NaN;
        }

        private static void Jump(Trial trial, out float height, out float air, out float length)
        {
            height = 0f;
            air = float.NaN;
            length = 0f;
            float baseY = float.NaN, jumpT = float.NaN;
            Vector3 jumpAt = Vector3.zero;
            for (int i = 1; i < trial.Samples.Count; i++)
            {
                Sample s = trial.Samples[i];
                if (float.IsNaN(jumpT) && s.Jumped)
                {
                    // El salto arrancó en el tick anterior: se mide desde ahí (pies en el piso).
                    Sample before = trial.Samples[i - 1];
                    jumpT = before.T;
                    baseY = before.Position.y;
                    jumpAt = before.Position;
                }
                if (float.IsNaN(jumpT)) continue;
                height = Mathf.Max(height, s.Position.y - baseY);
                if (s.Landed && float.IsNaN(air))
                {
                    air = s.T - jumpT;
                    length = Vector2.Distance(new Vector2(jumpAt.x, jumpAt.z), new Vector2(s.Position.x, s.Position.z));
                }
            }
        }

        private void Write()
        {
            var values = new List<(string key, float value)>();
            Trial Get(string key) => trials.Find(t => t.Key == key);

            Trial jog = Get("trote");
            float jogSpeed = Plateau(jog, 2f, 3f);
            values.Add(("trote", jogSpeed));
            values.Add(("trote_arranque", TimeToReach(jog, 0f, jogSpeed)));
            values.Add(("trote_frenada", TimeToStop(jog, 3f)));

            Trial run = Get("correr");
            float runSpeed = Plateau(run, 2f, 3f);
            values.Add(("correr", runSpeed));
            values.Add(("correr_frenada", TimeToStop(run, 3f)));
            values.Add(("correr_costado", Plateau(Get("costado"), 2f, 3f)));
            values.Add(("correr_atras", Plateau(Get("atras"), 2f, 3f)));

            Trial crouch = Get("agachado");
            float crouchSpeed = Plateau(crouch, 2.6f, 3.4f);
            values.Add(("agachado", crouchSpeed));
            values.Add(("agachado_arranque", TimeToReach(crouch, 0.4f, crouchSpeed)));

            values.Add(("vuelta_arranque", TimeToReach(Get("vuelta"), 0f, jogSpeed)));
            Trial reverse = Get("reversa");
            values.Add(("reversa", TimeToReverse(reverse, 1.5f, Plateau(reverse, 2.6f, 3f))));

            Jump(Get("salto"), out float h, out float air, out _);
            values.Add(("salto_altura", h));
            values.Add(("salto_aire", air));
            Jump(Get("salto-corriendo"), out h, out air, out float length);
            values.Add(("salto_corriendo_altura", h));
            values.Add(("salto_corriendo_aire", air));
            values.Add(("salto_corriendo_largo", length));

            var json = new StringBuilder("{\n");
            for (int i = 0; i < values.Count; i++)
            {
                string number = float.IsNaN(values[i].value) ? "null" : values[i].value.ToString("0.###", CultureInfo.InvariantCulture);
                json.Append($"  \"{values[i].key}\": {number}{(i < values.Count - 1 ? "," : "")}\n");
            }
            json.Append("}\n");
            File.WriteAllText(Path.Combine(folder, "medicion.json"), json.ToString());

            var raw = new StringBuilder("prueba,t,x,y,z,velocidad,piso\n");
            foreach (Trial trial in trials)
            {
                foreach (Sample s in trial.Samples)
                    raw.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1:0.###},{2:0.###},{3:0.###},{4:0.###},{5:0.###},{6}\n",
                        trial.Key, s.T, s.Position.x, s.Position.y, s.Position.z, s.Speed, s.Grounded ? 1 : 0));
            }
            File.WriteAllText(Path.Combine(folder, "muestras.csv"), raw.ToString());
            Debug.Log("[Litoral] Medición de movimiento: " + json.ToString().Replace("\n", " "));
        }

        private System.Collections.IEnumerator Record()
        {
            int frameIndex = 0;
            while (!finished && frameIndex < FramesPerSecond * 90)
            {
                yield return new WaitForEndOfFrame();
                if (Time.frameCount < WarmupFrames || index < 0) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frameIndex:D5}.jpg"), shot.EncodeToJPG(90));
                Destroy(shot);
                frameIndex++;
            }
            for (int i = 0; i < 3; i++) yield return null;
            Debug.Log($"[Litoral] Prueba de movimiento grabada: {frameIndex} cuadros en {folder}");
            CommandLine.Quit();
        }
    }
}
