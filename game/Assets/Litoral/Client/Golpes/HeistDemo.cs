using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Roles;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Demo grabada del golpe chico. Con "-demo-golpe &lt;carpeta&gt;" el jugador llega al kiosco como vecino
    /// (el menú no lo deja robar), se pone el pasamontañas, anula el panel de alarma, fuerza la puerta de servicio,
    /// le pide la llave al encargado, abre la caja fuerte y el gabinete, pasa al salón (un cliente quiere salir
    /// corriendo: se le apunta), controla al cajero, abre la caja, rompe una vitrina y se escapa.
    /// Cada frame se guarda como JPG y al final se cierra.
    /// </summary>
    public sealed class HeistDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 20;
        private const int MaxFrames = FramesPerSecond * 150;
        private const float Arrive = 0.35f;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private ShopSite site;
        [SerializeField] private Barrio.PassMonitor monitor;

        private readonly List<Step> steps = new List<Step>();
        private string folder;
        private Transform frame;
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
            public bool HoldMask;
            public int Option = -1;
        }

        private void Awake()
        {
            folder = CommandLine.Get("-demo-golpe");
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
            if (CommandLine.Has("-arresto")) BuildArrestSteps();
            else BuildSteps();
        }

        private void Start()
        {
            Vector3 start = P(-7f, -1.6f);
            yaw = Heading(start, P(6.5f, -1.2f));
            character.Teleport(start, yaw);
            monitor.Teleport(start);
            character.SetInputSource(this);
            StartCoroutine(Record());
        }

        /// <summary>Punto en los ejes del kiosco (X a lo largo del frente, Y hacia adentro).</summary>
        private Vector3 P(float x, float y) => frame.TransformPoint(new Vector3(x, 0f, y));

        private void BuildSteps()
        {
            HeistState S() => heist.State;
            Vector3 panel = site.Panel.position;
            Vector3 manager = site.Employees[1].Spot.position;
            Vector3 cashier = site.Employees[0].Spot.position;

            Walk("llegar al panel como vecino", panel);
            Add("ver que no se puede", (s, t) => t >= 2.2f, (s, t) => Face(P(6.5f, 0f)), option: 0);
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(6.5f, 0f)), holdMask: true);
            Add("pausa", (s, t) => t >= 1.2f, (s, t) => Face(P(6.5f, 0f)));
            Add("manipular el panel", (s, t) => S().Alarm == AlarmState.Disabled || t > 12f, (s, t) => Face(P(6.5f, 0f)), option: 0);
            Walk("ir al pasillo", P(8.1f, -0.9f));
            Walk("ir a la puerta de servicio", site.ServiceDoorOutside.position);
            Add("forzar la puerta", (s, t) => S().ServiceDoor == DoorState.Open || t > 6f, (s, t) => Face(P(7.1f, 11.1f)), option: 0);
            Add("pausa", (s, t) => t >= 0.8f, (s, t) => Face(P(6f, 11.1f)));
            Walk("entrar al depósito", P(5.6f, 11.3f));
            Add("apuntar al encargado", (s, t) => S().Employees[1].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(manager));
            Walk("acercarse", P(4.4f, 11.7f), aim: manager);
            Add("pedir la llave", (s, t) => S().HasKey || t > 5f, (s, t) => Aim(manager), option: 0);
            Walk("ir a la caja fuerte", site.Fixtures[4].Stand.position, aim: manager);
            Add("abrir la caja fuerte", (s, t) => S().Fixtures[4].Opened || t > 10f, (s, t) => Face(P(3.0f, 13.4f)), option: 0);
            Add("mirar", (s, t) => t >= 1.2f, (s, t) => Face(P(3.0f, 13.4f)));
            Walk("ir al gabinete", site.Fixtures[3].Stand.position);
            Add("revisar el gabinete", (s, t) => S().Fixtures[3].Opened || t > 8f, (s, t) => Face(P(0.4f, 9.6f)), option: 0);
            Walk("ir a la puerta del salón", P(1.35f, 8.7f));
            Walk("entrar al salón", P(1.5f, 7.2f));
            Add("apuntar al cliente que huye",
                (s, t) => S().Customers[1].State == CustomerState.Down || S().Customers[1].State == CustomerState.Gone || t > 3f,
                (s, t) => Aim(heist.State.Customers[1].Body.Position.ToUnity()));
            Add("apuntar al cajero", (s, t) => S().Employees[0].State == EmployeeState.HandsUp || t > 3f, (s, t) => Aim(cashier));
            Walk("ir a la caja", P(3.6f, 6.6f), aim: cashier);
            Walk("ponerse frente a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            Walk("rodear el mostrador", P(5.8f, 5.8f));
            Walk("bajar", P(5.8f, 3.9f));
            Walk("ir a la vitrina", site.Fixtures[2].Stand.position);
            Add("romper el vidrio", (s, t) => S().Fixtures[2].Opened || t > 4f, (s, t) => Face(P(0.5f, 3.9f)), option: 0);
            Add("mirar", (s, t) => t >= 1.0f, (s, t) => Face(P(0.5f, 3.9f)));
            Walk("ir a la puerta", site.FrontDoorInside.position, sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("escaparse", P(-62f, -1.6f), sprint: true, until: () => S().Outcome != HeistOutcome.InProgress);
            Add("final", (s, t) => t >= 4.5f, (s, t) => Face(P(-80f, -1.6f)));
        }

        /// <summary>Variante "-arresto": entra a cara cubierta por adelante, no controla a nadie y espera a la policía.</summary>
        private void BuildArrestSteps()
        {
            HeistState S() => heist.State;
            Add("ponerse el pasamontañas", (s, t) => roles.Role.IsRobber || t > 5f, (s, t) => Face(P(5.2f, 0f)), holdMask: true);
            Walk("ir a la puerta", site.FrontDoorOutside.position);
            Walk("entrar", P(5.6f, 3.0f));
            Walk("rodear el mostrador", P(5.9f, 5.9f));
            Walk("ir a la caja", site.Fixtures[0].Stand.position);
            Add("abrir la caja", (s, t) => S().Fixtures[0].Opened || t > 9f, (s, t) => Face(P(4.4f, 4.9f)), option: 0);
            Walk("volver a rodear el mostrador", P(5.9f, 5.9f), sprint: true);
            Walk("ir a la puerta", P(5.6f, 2.6f), sprint: true);
            Walk("salir", site.FrontDoorOutside.position, sprint: true);
            Walk("esperar en la vereda", P(-4f, -1.6f));
            Add("esperar a la policía", (s, t) => S().Outcome != HeistOutcome.InProgress || t > 60f, (s, t) => Face(P(-30f, -6f)));
            Add("esposado y libre", (s, t) => t >= 7f, (s, t) => Look());
        }

        private void Walk(string name, Vector3 target, bool sprint = false, Vector3? aim = null, Func<bool> until = null) =>
            Add(name, (s, t) => Reached(s, target) || (until != null && until()) || t > 25f,
                (s, t) => GoTo(s, target, sprint, aim));

        private void Add(string name, Func<CharacterState, float, bool> done, Func<CharacterState, float, CharacterInput> input,
            bool holdMask = false, int option = -1) =>
            steps.Add(new Step { Name = name, Done = done, Input = input, HoldMask = holdMask, Option = option });

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (Time.frameCount < WarmupFrames || finished) return Look();

            Step step = steps[stepIndex];
            roles.ForceHoldMask = step.HoldMask;
            heist.HeldOverride = step.Option;
            CharacterInput input = step.Input(state, stepTime);
            stepTime += 1f / FramesPerSecond;
            if (step.Done(state, stepTime))
            {
                Debug.Log($"[Litoral] Demo golpe: terminó \"{step.Name}\" a los {Time.frameCount / (float)FramesPerSecond:0.0} s " +
                    $"(alarma {heist.State.Alarm}, policía {heist.State.Police}, encima {heist.Bag.TotalValue})");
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
            Debug.Log($"[Litoral] Demo del golpe grabada: {frameIndex} cuadros en {folder}; resultado {heist.State.Outcome}, encima {heist.Bag.TotalValue}");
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
            pitch = Mathf.MoveTowards(pitch, 10f, 10f / FramesPerSecond);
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
            else yaw = Mathf.MoveTowardsAngle(yaw, heading, 260f / FramesPerSecond);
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
