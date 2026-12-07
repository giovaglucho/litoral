using System;
using System.IO;
using System.Text;
using Litoral.Simulation.Diagnostics;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Prueba de rendimiento de H1.2: la cámara recorre la esquina por un camino fijo y mide los FPS.
    /// Al terminar la vuelta muestra el resultado y lo guarda en "resultado-fps.txt" al lado del juego.
    /// Con -benchmark en la línea de comandos hace una vuelta y se cierra solo.
    /// Después de la vuelta: Tab pasa a cámara libre (WASD, mouse, Shift rápido, Q/E bajar/subir), R repite.
    /// </summary>
    public sealed class ArtBenchmark : MonoBehaviour
    {
        [Serializable]
        public struct Waypoint
        {
            public Vector3 position;
            public Vector3 lookAt;
        }

        [SerializeField] private Camera viewCamera;
        [SerializeField] private Waypoint[] route = Array.Empty<Waypoint>();
        [SerializeField] private float lapSeconds = 70f;
        [SerializeField] private float warmupSeconds = 2f;

        private readonly FrameTimeStats stats = new FrameTimeStats();
        private float routeTime;
        private bool running;
        private bool freeCamera;
        private bool exitAfterLap;
        private string summary = "";
        private float shownFps;
        private float fpsTimer;
        private int fpsFrames;
        private float yaw, pitch;
        private GUIStyle style;

        private void Start()
        {
            // La demo grabada (tools/video-demo.ps1) es de la pista de movimiento, la segunda escena
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-demo") >= 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(1);
                return;
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            exitAfterLap = Array.IndexOf(Environment.GetCommandLineArgs(), "-benchmark") >= 0;
            StartLap();
        }

        private void StartLap()
        {
            stats.Clear();
            routeTime = -warmupSeconds;
            running = true;
            freeCamera = false;
            Cursor.lockState = CursorLockMode.None;
        }

        private void Update()
        {
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f)
            {
                shownFps = fpsFrames / fpsTimer;
                fpsFrames = 0;
                fpsTimer = 0;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) CommandLine.Quit();
            if (running)
            {
                FollowRoute();
                return;
            }
            if (Input.GetKeyDown(KeyCode.R)) StartLap();
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                freeCamera = !freeCamera;
                Vector3 euler = viewCamera.transform.eulerAngles;
                yaw = euler.y;
                pitch = euler.x > 180 ? euler.x - 360 : euler.x;
                Cursor.lockState = freeCamera ? CursorLockMode.Locked : CursorLockMode.None;
            }
            if (freeCamera) MoveFreeCamera();
        }

        private void FollowRoute()
        {
            float dt = Time.unscaledDeltaTime;
            bool insideLap = routeTime >= 0f;   // el cuadro entero cae dentro de la vuelta (no cuenta la carga)
            routeTime += insideLap ? dt : Mathf.Min(dt, 0.1f);
            if (insideLap) stats.Add(dt);
            float t = Mathf.Clamp01(routeTime / lapSeconds);
            Sample(t, out Vector3 position, out Vector3 lookAt);
            viewCamera.transform.position = position;
            viewCamera.transform.rotation = Quaternion.LookRotation(lookAt - position);
            if (routeTime >= lapSeconds) FinishLap();
        }

        private void Sample(float t, out Vector3 position, out Vector3 lookAt)
        {
            int segments = route.Length - 1;
            float f = t * segments;
            int i = Mathf.Min(segments - 1, Mathf.FloorToInt(f));
            float u = f - i;
            Waypoint p0 = route[Mathf.Max(0, i - 1)], p1 = route[i], p2 = route[i + 1], p3 = route[Mathf.Min(route.Length - 1, i + 2)];
            position = CatmullRom(p0.position, p1.position, p2.position, p3.position, u);
            lookAt = CatmullRom(p0.lookAt, p1.lookAt, p2.lookAt, p3.lookAt, u);
        }

        private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u2 + (3f * b - a - 3f * c + d) * u3);
        }

        private void FinishLap()
        {
            running = false;
            summary = BuildReport();
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "resultado-fps.txt");
                File.WriteAllText(path, summary, Encoding.UTF8);
                Debug.Log("[Litoral] Resultado guardado en " + path + "\n" + summary);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Litoral] No se pudo guardar el resultado: " + e.Message);
            }
            if (exitAfterLap) CommandLine.Quit();
        }

        private string BuildReport()
        {
            var text = new StringBuilder();
            text.AppendLine("Litoral - prueba de arte H1.2 (esquina)");
            text.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"Placa de video: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB)");
            text.AppendLine($"Procesador: {SystemInfo.processorType} ({SystemInfo.processorCount} hilos)");
            text.AppendLine($"Memoria: {SystemInfo.systemMemorySize} MB");
            text.AppendLine($"Sistema: {SystemInfo.operatingSystem}");
            text.AppendLine($"Resolución: {Screen.width}x{Screen.height} ({(Screen.fullScreen ? "pantalla completa" : "ventana")})");
            text.AppendLine($"Cuadros medidos: {stats.Count} en {stats.TotalSeconds:0.0} s (sin límite de FPS)");
            text.AppendLine($"FPS promedio: {stats.AverageFps:0}");
            text.AppendLine($"FPS 1% más lento: {stats.OnePercentLowFps:0}");
            text.AppendLine($"FPS mínimo: {stats.MinFps:0}");
            return text.ToString();
        }

        private void MoveFreeCamera()
        {
            yaw += Input.GetAxis("Mouse X") * 2.5f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.5f, -85f, 85f);
            Transform t = viewCamera.transform;
            t.rotation = Quaternion.Euler(pitch, yaw, 0f);
            float speed = Input.GetKey(KeyCode.LeftShift) ? 14f : 4f;
            Vector3 move = t.forward * Axis(KeyCode.W, KeyCode.S) + t.right * Axis(KeyCode.D, KeyCode.A)
                + Vector3.up * Axis(KeyCode.E, KeyCode.Q);
            t.position += move * (speed * Time.unscaledDeltaTime);
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.white } };
            string header = running
                ? (routeTime < 0 ? "Preparando la medición..." : $"Midiendo: {Mathf.Clamp01(routeTime / lapSeconds) * 100f:0}%")
                : summary + "\nR: repetir medición · Tab: cámara libre · Esc: salir";
            GUI.Box(new Rect(10, 10, 520, running ? 60 : 300), GUIContent.none);
            GUI.Label(new Rect(20, 14, 500, 290), $"FPS ahora: {shownFps:0}\n{header}", style);
        }
    }
}
