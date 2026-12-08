using System.Collections;
using System.IO;
using Litoral.Client.Barrio;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Client.Map;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Demo grabada de las herramientas de prueba (MB.1). Con "-demo-pruebas &lt;carpeta&gt;" (y -modo-prueba):
    /// abre el mapa, marca el kiosco y se teletransporta, vuela por arriba de la cuadra, aterriza en el lugar
    /// caminable más cercano y se teletransporta al Paso. Cada cuadro se guarda como JPG.
    /// </summary>
    public sealed class TestToolsDemo : MonoBehaviour, ICharacterInputSource
    {
        private const int FramesPerSecond = 30;
        private const int WarmupFrames = 30;

        [SerializeField] private PlayerCharacter character;
        [SerializeField] private ShoulderCamera shoulderCamera;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private BigMap map;
        [SerializeField] private TestTools tools;

        private string folder;
        private float yaw;
        private float pitch = 14f;
        private bool finished;

        private void Awake()
        {
            folder = CommandLine.Get("-demo-pruebas");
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
            yaw = character.transform.eulerAngles.y;
            character.SetInputSource(this);
            StartCoroutine(Record());
            StartCoroutine(Script());
        }

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch) =>
            new CharacterInput { LookYaw = yaw, LookPitch = pitch };

        private void LateUpdate()
        {
            shoulderCamera.Yaw = yaw;
            shoulderCamera.Pitch = pitch;
        }

        private static IEnumerator Seconds(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * FramesPerSecond); i++) yield return null;
        }

        private IEnumerator Script()
        {
            while (Time.frameCount < WarmupFrames) yield return null;
            yield return Seconds(1.5f);

            // 1 · Doble clic en el mapa, sobre el kiosco
            Vector3 kiosk = map.FindPlace("Kiosco").Position();
            yield return PickOnMap(kiosk, 1.4f);
            tools.TeleportNear(kiosk);
            yaw = Heading(character.transform.position, kiosk);
            yield return Seconds(3f);

            // 2 · V: volar por arriba de la cuadra
            tools.ToggleFlying();
            tools.DemoFly = Vector3.up * 8f;
            pitch = 30f;
            yield return Seconds(2.2f);
            Vector3 bank = map.FindPlace("Banco Ribereño").Position();
            Vector3 toBank = bank - character.transform.position;
            toBank.y = 0f;
            float flyTime = Mathf.Clamp(toBank.magnitude / 24f, 2f, 7f);
            tools.DemoFly = toBank / flyTime;
            for (int i = 0; i < Mathf.RoundToInt(flyTime * FramesPerSecond); i++)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, Heading(Vector3.zero, toBank), 120f / FramesPerSecond);
                yield return null;
            }
            tools.DemoFly = Vector3.zero;
            yield return Seconds(0.8f);

            // 3 · V otra vez: aterriza en el lugar caminable más cercano
            tools.DemoFly = null;
            tools.ToggleFlying();
            pitch = 14f;
            yield return Seconds(3f);

            // 4 · Doble clic en el mapa, sobre el Paso
            Vector3 pass = map.FindPlace("El Paso").Position();
            yield return PickOnMap(pass, 0.9f);
            tools.TeleportNear(pass);
            monitor.Teleport(character.transform.position);
            yield return Seconds(3.5f);
            finished = true;
        }

        private IEnumerator PickOnMap(Vector3 target, float zoom)
        {
            map.Open();
            map.DemoCenter((character.transform.position + target) / 2f, zoom);
            Vector2 from = map.DemoScreenOf(character.transform.position) + new Vector2(60f, 40f);
            int frames = Mathf.RoundToInt(1.2f * FramesPerSecond);
            for (int i = 0; i <= frames; i++)
            {
                map.DemoMouse = Vector2.Lerp(from, map.DemoScreenOf(target), Mathf.SmoothStep(0f, 1f, i / (float)frames));
                yield return null;
            }
            yield return Seconds(1f);
            map.Close();
        }

        private static float Heading(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        private IEnumerator Record()
        {
            int frameIndex = 0;
            while (!finished && frameIndex < FramesPerSecond * 60)
            {
                yield return new WaitForEndOfFrame();
                if (Time.frameCount < WarmupFrames) continue;
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, $"cuadro_{frameIndex:D5}.jpg"), shot.EncodeToJPG(90));
                Destroy(shot);
                frameIndex++;
            }
            Debug.Log($"[Litoral] Demo de pruebas grabada: {frameIndex} cuadros en {folder}");
            CommandLine.Quit();
        }
    }
}
