using System.Collections.Generic;
using System.Globalization;
using Litoral.Client.Cameras;
using Litoral.Client.Characters;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// El jugador conectado (F1): predice su propio movimiento y lo corrige con lo que dice el servidor; a los demás los
    /// dibuja un poco en el pasado, entre dos fotos del servidor. Arriba a la izquierda muestra los números de la red.
    /// Opciones: "-conectar host:puerto", "-titere guion", "-latencia ms" (ida y vuelta simulada), "-perdida %",
    /// "-demora-dibujo ms" (cuánto en el pasado se dibuja a los demás; 100 por defecto).
    /// En el log anota cada salto propio y cada salto ajeno visto, con la hora del sistema, para medir la demora.
    /// </summary>
    public sealed class NetClientHost : MonoBehaviour
    {
        private static readonly Color[] Shirts =
        {
            new Color(1f, 1f, 1f), new Color(0.55f, 0.85f, 1.4f), new Color(1.5f, 0.7f, 0.45f), new Color(0.6f, 1.4f, 0.6f),
            new Color(1.4f, 1.3f, 0.4f), new Color(1.3f, 0.6f, 1.3f), new Color(0.5f, 1.3f, 1.3f), new Color(1.4f, 0.5f, 0.6f),
        };

        private sealed class Remote
        {
            public RemoteCharacter View;
            public readonly RemoteBuffer Buffer = new RemoteBuffer();
        }

        private readonly Dictionary<byte, Remote> remotes = new Dictionary<byte, Remote>();
        private readonly List<byte> gone = new List<byte>();
        private readonly Dictionary<string, Color> originalColors = new Dictionary<string, Color>();
        private readonly ClientPrediction prediction = new ClientPrediction();
        private readonly ServerClockEstimate serverClock = new ServerClockEstimate();
        private PlayerCharacter player;
        private SimulationRunner runner;
        private ShoulderCamera shoulderCamera;
        private GameObject modelTemplate;
        private NetClient client;
        private NetInputRecorder recorder;
        private PuppetInput puppet;
        private float tickSeconds;
        private float renderDelay = 0.1f;
        private int lagMs;
        private float lossPercent;
        private int ownJumps;
        private float statsTimer;
        private int statsCount;
        private long lastSent;
        private long lastReceived;
        private float upRate;
        private float downRate;
        private GUIStyle style;
        private GUIStyle nameStyle;

        private void Start()
        {
            player = FindAnyObjectByType<PlayerCharacter>();
            runner = FindAnyObjectByType<SimulationRunner>();
            shoulderCamera = FindAnyObjectByType<ShoulderCamera>();
            modelTemplate = player.GetComponentInChildren<Animator>(true).gameObject;
            foreach (Renderer renderer in modelTemplate.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("Ropa") && renderer.sharedMaterial != null) originalColors[renderer.name] = renderer.sharedMaterial.color;
            }
            tickSeconds = (float)runner.Clock.TickDuration;

            Characters.ICharacterInputSource source = player.InputSource;
            string script = CommandLine.Get("-titere");
            if (script != null)
            {
                puppet = PuppetInput.Load(script);
                source = puppet;
                shoulderCamera.ExternalControl = true;
                Debug.Log($"[Red] títere con el guion \"{puppet.Name}\"");
            }
            recorder = new NetInputRecorder(source);
            player.SetInputSource(recorder);

            if (int.TryParse(CommandLine.Get("-demora-dibujo"), out int delayMs)) renderDelay = delayMs / 1000f;
            int.TryParse(CommandLine.Get("-latencia"), out lagMs);
            float.TryParse(CommandLine.Get("-perdida"), NumberStyles.Float, CultureInfo.InvariantCulture, out lossPercent);

            client = new NetClient();
            client.Log += message => Debug.Log($"[Red] {message}");
            client.Welcomed += OnWelcome;
            client.SnapshotReceived += OnSnapshot;
            if (lagMs > 0 || lossPercent > 0f)
            {
                client.SetLag(lagMs, lossPercent);
                Debug.Log($"[Red] internet simulada: {lagMs} ms de ida y vuelta, {lossPercent:0.#} % perdido");
            }
            string[] address = CommandLine.Get("-conectar").Split(':');
            int port = address.Length > 1 && int.TryParse(address[1], out int p) ? p : NetProtocol.DefaultPort;
            client.Connect(address[0], port);
            runner.Ticked += OnTick;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.Ticked -= OnTick;
            client?.Dispose();
        }

        private void OnWelcome(byte id, SpawnPoint spawn)
        {
            player.Teleport(spawn.Position.ToUnity(), spawn.Yaw);
            shoulderCamera.Yaw = spawn.Yaw;
            puppet?.SetYaw(spawn.Yaw);
            prediction.Reset();
            ownJumps = 0;
            recorder.Enabled = true;
            foreach (Renderer renderer in modelTemplate.GetComponentsInChildren<Renderer>(true)) Tint(renderer, id);
        }

        /// <summary>Después de cada tick del jugador: guarda la orden con el resultado y la manda.</summary>
        private void OnTick(float deltaTime)
        {
            if (!recorder.HasCommand) return;
            CharacterInput command = recorder.Take();
            uint seq = prediction.Record(command, player.State);
            if (player.State.JustJumped)
            {
                ownJumps++;
                Debug.Log($"[Red] salto-propio jugador={client.Id} n={ownJumps & 0xFF} t={NetBootstrap.Now.ToString("0.0000", CultureInfo.InvariantCulture)}");
            }
            client.SendInputs(seq, prediction.Recent(NetProtocol.InputRedundancy));
        }

        private void OnSnapshot(uint tick, List<PlayerSnapshot> players)
        {
            double serverTime = tick * (double)tickSeconds;
            serverClock.Observe(serverTime);
            gone.Clear();
            gone.AddRange(remotes.Keys);
            foreach (PlayerSnapshot snapshot in players)
            {
                if (snapshot.Id == client.Id)
                {
                    prediction.Reconcile(snapshot, player.State, command => player.Resimulate(command, tickSeconds));
                    continue;
                }
                gone.Remove(snapshot.Id);
                if (!remotes.TryGetValue(snapshot.Id, out Remote remote)) remote = remotes[snapshot.Id] = Spawn(snapshot.Id);
                remote.Buffer.Add(serverTime, snapshot);
            }
            foreach (byte id in gone)
            {
                Destroy(remotes[id].View.gameObject);
                remotes.Remove(id);
                Debug.Log($"[Red] se fue el jugador {id}");
            }
        }

        private void Update()
        {
            client?.Poll();
            serverClock.Advance(Time.unscaledDeltaTime);
            double renderTime = serverClock.Time - renderDelay;
            foreach (Remote remote in remotes.Values)
            {
                if (!remote.Buffer.Sample(renderTime, out PlayerSnapshot snapshot)) continue;
                if (remote.View.Show(snapshot))
                {
                    Debug.Log($"[Red] salto-visto jugador={remote.View.Id} n={snapshot.Jumps} " +
                        $"t={NetBootstrap.Now.ToString("0.0000", CultureInfo.InvariantCulture)}");
                }
            }
            if (puppet != null) shoulderCamera.Yaw = Mathf.LerpAngle(shoulderCamera.Yaw, puppet.Yaw, 1f - Mathf.Exp(-4f * Time.deltaTime));

            statsTimer += Time.unscaledDeltaTime;
            if (statsTimer >= 1f && client != null)
            {
                upRate = (client.BytesSent - lastSent) / statsTimer / 1024f;
                downRate = (client.BytesReceived - lastReceived) / statsTimer / 1024f;
                lastSent = client.BytesSent;
                lastReceived = client.BytesReceived;
                statsTimer = 0f;
                if (++statsCount % 5 == 0) LogStats();
            }
        }

        private void LogStats()
        {
            Debug.Log($"[Red] cliente {client.Id}: ida y vuelta {client.RoundTripMs} ms; sube {upRate:0.0} kB/s, baja {downRate:0.0} kB/s; " +
                $"correcciones {prediction.Corrections} (error máx. {prediction.MaxError * 100f:0.#} cm); sin confirmar {prediction.Pending}; " +
                $"perdidos simulados {client.SimulatedDrops}");
        }

        private Remote Spawn(byte id)
        {
            var root = new GameObject($"Jugador {id} (remoto)");
            root.SetActive(false);
            GameObject model = Instantiate(modelTemplate, root.transform, false);
            model.name = "Modelo";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            // Las piezas quedan prendidas o apagadas como en el modelo propio; solo se deshace lo que la cámara oculta de cerca.
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Tint(renderer, id);
            }
            if (model.TryGetComponent(out Roles.BalaclavaView balaclava)) balaclava.SetWorn(false);
            var view = root.AddComponent<RemoteCharacter>();
            view.Id = id;
            view.Tuning = player.Tuning;
            var driver = root.AddComponent<CharacterAnimatorDriver>();
            driver.Bind(view, model.GetComponentInChildren<Animator>(true));
            root.SetActive(true);
            Debug.Log($"[Red] apareció el jugador {id}");
            return new Remote { View = view };
        }

        /// <summary>Cada jugador con la ropa de un color (el 1, la de siempre), para distinguirlos.</summary>
        private void Tint(Renderer renderer, byte id)
        {
            if (!renderer.name.StartsWith("Ropa") || !originalColors.TryGetValue(renderer.name, out Color original)) return;
            renderer.material.color = id <= 1 ? original : Shirts[(id - 1) % Shirts.Length] * new Color(0.75f, 0.75f, 0.75f, 1f);
        }

        private void OnGUI()
        {
            if (client == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.Max(12, Screen.height / 34) };
                style.normal.textColor = Color.white;
            }
            string who = client.HasWelcome ? $"Jugador {client.Id}" : "Conectando…";
            if (puppet != null) who += $" (títere: {puppet.Name})";
            string lag = lagMs > 0 || lossPercent > 0f ? $"\nInternet simulada: {lagMs} ms, {lossPercent:0.#} % perdido" : "";
            string text = $"{who}\nIda y vuelta: {client.RoundTripMs} ms · sube {upRate:0.0} kB/s · baja {downRate:0.0} kB/s" +
                $"\nCorrecciones: {prediction.Corrections} · otros: {remotes.Count}{lag}";
            // Arriba al centro, debajo de la brújula (a la izquierda está el minimapa).
            float width = style.fontSize * 24f;
            float height = style.fontSize * (lag.Length > 0 ? 5.4f : 4.2f);
            GUI.Box(new Rect((Screen.width - width) * 0.5f, Screen.height * 0.075f, width, height), text, style);

            Camera view = Camera.main;
            if (view == null) return;
            foreach (Remote remote in remotes.Values)
            {
                Vector3 screen = view.WorldToScreenPoint(remote.View.transform.position + Vector3.up * 2.1f);
                if (screen.z <= 0f) continue;
                var rect = new Rect(screen.x - 80f, Screen.height - screen.y - 14f, 160f, 28f);
                nameStyle ??= new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = style.fontSize,
                };
                string name = $"Jugador {remote.View.Id}";
                nameStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), name, nameStyle);
                nameStyle.normal.textColor = Color.white;
                GUI.Label(rect, name, nameStyle);
            }
        }
    }
}
