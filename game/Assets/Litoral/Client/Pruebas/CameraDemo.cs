using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Demo grabada de la cámara (MB.2). Con "-demo-camara &lt;carpeta&gt;" el personaje recorre los lugares donde la cámara
    /// fallaba y la mueve igual cada vez: en la calle mira todo arriba y todo abajo, da una vuelta y salta; en el Puente
    /// se pone de espaldas a la baranda; después recorre el pasillo del kiosco y gira adentro del salón. Guarda cada
    /// cuadro como JPG y fotos fijas (foto-*.png) en los mismos momentos, para comparar antes y después.
    /// </summary>
    public sealed class CameraDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 30;
        private const int MaxFrames = FramesPerSecond * 120;
        private const float Arrive = 0.35f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private ShopSite site;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private Transform frame;
        private int stepIndex;
        private float stepTime;
        private float yaw;
        private float pitch = 10f;
        private bool finished;
        private string pendingStill;

        private sealed class Step
        {
            public string Name;
            public float Seconds;
            public Func<CharacterState, float, CharacterInput> Input;
            public Action Begin;
            public bool Begun;
            public string Still;
            public float StillAt;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-camara");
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
            BuildSteps();
            StartCoroutine(Record());
        }

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro).</summary>
        private Vector3 P(float x, float y) => frame.TransformPoint(new Vector3(x, 0f, y));

        /// <summary>Rumbo del kiosco hacia adentro (eje Y del kiosco) en grados del mundo.</summary>
        private float KioskInward => frame.eulerAngles.y;

        private void BuildSteps()
        {
            // 1 · En la calle, frente al kiosco: encuadre normal, todo arriba, todo abajo, una vuelta y un salto.
            Vector3 street = P(4f, -9f);
            Add("en la calle", 1.6f, (s, t) => Look(), begin: () => Place(street, KioskInward + 180f), still: "calle", stillAt: 1.2f);
            Add("mirar todo arriba", 2.4f, (s, t) => Tilt(-60f, 60f), still: "calle-arriba", stillAt: 2.2f);
            Add("mirar todo abajo", 3.0f, (s, t) => Tilt(75f, 60f), still: "calle-abajo", stillAt: 2.8f);
            Add("volver", 1.2f, (s, t) => Tilt(10f, 80f));
            Add("una vuelta", 4.0f, (s, t) => Orbit(90f));
            Add("saltar", 1.6f, (s, t) => Jump(t), still: "salto", stillAt: 0.35f);

            // 2 · En el Puente, de espaldas a la baranda: la cámara queda contra los caños.
            Add("al Puente, contra la baranda", 1.8f, (s, t) => Look(), begin: () => Place(Ground(new Vector3(700f, 0f, 393.6f)), 0f),
                still: "baranda", stillAt: 1.4f);
            Add("girar a lo largo de la baranda", 3.0f, (s, t) => Sweep(0f, 70f, t, 3f), still: "baranda-girando", stillAt: 1.5f);
            Add("mirar arriba contra la baranda", 2.0f, (s, t) => Tilt(-60f, 60f), still: "baranda-arriba", stillAt: 1.8f);

            // 3 · El pasillo lateral del kiosco (2,6 m) y la puerta de servicio: de frente, a los costados y hacia atrás.
            Add("al pasillo del kiosco", 1.5f, (s, t) => Look(), begin: () => Place(P(8.45f, -0.6f), KioskInward), still: "pasillo", stillAt: 1.2f);
            Add("caminar por el pasillo", 4.5f, (s, t) => GoTo(s, P(8.45f, 8.5f)), still: "pasillo-adentro", stillAt: 3.0f);
            Add("mirar a un costado en el pasillo", 2f, (s, t) => Sweep(KioskInward, 90f, t, 4f), still: "pasillo-costado-1", stillAt: 1f);
            Add("mirar al otro costado", 2f, (s, t) => Sweep(KioskInward, 90f, t + 2f, 4f), still: "pasillo-costado-2", stillAt: 1f);
            Add("mirar atrás en el pasillo", 2.4f, (s, t) => Sweep(KioskInward, 150f, t, 2.4f), still: "pasillo-atras", stillAt: 2.2f);

            // 4 · Adentro del salón: una vuelta y mirar arriba.
            Add("al salón", 1.5f, (s, t) => Look(), begin: () => Place(P(4.2f, 3.0f), KioskInward), still: "salon", stillAt: 1.2f);
            Add("vuelta en el salón", 4.0f, (s, t) => Orbit(90f), still: "salon-vuelta", stillAt: 2.0f);
            Add("mirar arriba en el salón", 2.2f, (s, t) => Tilt(-60f, 60f), still: "salon-arriba", stillAt: 2.0f);
            Add("final", 0.8f, (s, t) => Tilt(10f, 80f));
        }

        private void Add(string name, float seconds, Func<CharacterState, float, CharacterInput> input, Action begin = null,
            string still = null, float stillAt = 0f) =>
            steps.Add(new Step { Name = name, Seconds = seconds, Input = input, Begin = begin, Still = still, StillAt = stillAt });

        private void Place(Vector3 position, float heading)
        {
            yaw = heading;
            pitch = 10f;
            character.Teleport(position, heading);
            monitor.Teleport(position);
        }

        private static Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 80f)) p.y = hit.point.y;
            return p;
        }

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
            if (step.Still != null && pendingStill == null && stepTime >= step.StillAt)
            {
                pendingStill = step.Still;
                step.Still = null;
            }
            if (stepTime >= step.Seconds)
            {
                Debug.Log($"[Litoral] Demo cámara: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s");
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
                if (pendingStill != null) File.WriteAllBytes(Path.Combine(folder, $"foto-{pendingStill}.png"), shot.EncodeToPNG());
                pendingStill = null;
                Destroy(shot);
                frameIndex++;
            }
            Debug.Log($"[Litoral] Demo de la cámara grabada: {frameIndex} cuadros en {folder}");
            CommandLine.Quit();
        }

        /// <summary>Inclina la cámara hacia ese ángulo (la cámara lo limita a su rango).</summary>
        private CharacterInput Tilt(float target, float degreesPerSecond)
        {
            pitch = Mathf.MoveTowards(pitch, target, degreesPerSecond / FramesPerSecond);
            return Look();
        }

        private CharacterInput Orbit(float degreesPerSecond)
        {
            yaw += degreesPerSecond / FramesPerSecond;
            pitch = Mathf.MoveTowards(pitch, 10f, 30f / FramesPerSecond);
            return Look();
        }

        /// <summary>Va y vuelve de un lado al otro alrededor de un rumbo.</summary>
        private CharacterInput Sweep(float center, float amplitude, float t, float seconds)
        {
            yaw = center + amplitude * Mathf.Sin(t / seconds * Mathf.PI * 2f);
            pitch = Mathf.MoveTowards(pitch, 10f, 30f / FramesPerSecond);
            return Look();
        }

        private CharacterInput Jump(float t)
        {
            CharacterInput input = Look();
            input.JumpPressed = t < 1f / FramesPerSecond;
            return input;
        }

        private CharacterInput GoTo(CharacterState s, Vector3 target)
        {
            float dx = target.x - s.Position.X, dz = target.z - s.Position.Z;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            if (distance <= Arrive) return Look();
            float heading = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, heading, 220f / FramesPerSecond);
            pitch = Mathf.MoveTowards(pitch, 10f, 10f / FramesPerSecond);
            float delta = Mathf.DeltaAngle(yaw, heading) * Mathf.Deg2Rad;
            float scale = Mathf.Clamp01(distance / 0.8f);
            CharacterInput input = Look();
            input.MoveForward = Mathf.Cos(delta) * scale;
            input.MoveRight = Mathf.Sin(delta) * scale;
            input.Walk = true;
            return input;
        }

        private CharacterInput Look() => new CharacterInput { LookYaw = yaw, LookPitch = pitch };
    }
}
