using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// El servidor de F1 dentro de la build: usa la misma escena (para que los choques sean los mismos), apaga el jugador
    /// propio y le da a cada jugador conectado un cuerpo para chocar. Los cuerpos de los jugadores no chocan entre sí
    /// (en F1 cada cliente tampoco choca con los demás). Cada 5 s anota en el log cuántos son y cuánto se manda.
    /// </summary>
    public sealed class NetServerHost : MonoBehaviour
    {
        private static readonly Vector2[] Offsets =
        {
            new Vector2(0f, 0f), new Vector2(1.4f, 0f), new Vector2(-1.4f, 0f), new Vector2(0f, -1.6f),
            new Vector2(1.4f, -1.6f), new Vector2(-1.4f, -1.6f), new Vector2(0f, -3.2f), new Vector2(1.4f, -3.2f),
        };

        private readonly Dictionary<byte, CharacterController> bodies = new Dictionary<byte, CharacterController>();
        private PlayerCharacter player;
        private SimulationRunner runner;
        private NetServer server;
        private float statsTimer;
        private long lastSent;
        private long lastReceived;

        private void Start()
        {
            Application.targetFrameRate = 120;
            player = FindAnyObjectByType<PlayerCharacter>();
            runner = FindAnyObjectByType<SimulationRunner>();
            // El jugador de la escena no juega: solo marca dónde aparecen los demás.
            player.enabled = false;
            player.Body.enabled = false;

            server = new NetServer(player.Tuning, (float)runner.Clock.TickDuration)
            {
                SpawnFor = SpawnFor,
                CreateBody = CreateBody,
                RemoveBody = RemoveBody,
            };
            server.Log += message => Debug.Log($"[Red] {message}");
            if (!server.Start(NetBootstrap.Port, !CommandLine.Has("-publico")))
            {
                CommandLine.Quit();
                return;
            }
            runner.Ticked += OnTick;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.Ticked -= OnTick;
            server?.Dispose();
        }

        private void OnTick(float deltaTime) => server.Step();

        private void Update()
        {
            server?.Poll();
            statsTimer += Time.unscaledDeltaTime;
            if (statsTimer < 5f || server == null) return;
            long sent = server.BytesSent - lastSent;
            long received = server.BytesReceived - lastReceived;
            lastSent = server.BytesSent;
            lastReceived = server.BytesReceived;
            int players = Mathf.Max(1, server.PlayerCount);
            int lost = 0;
            foreach (ServerPlayer p in server.World.Players) lost += p.LostInputs;
            Debug.Log($"[Red] servidor: {server.PlayerCount} jugadores; por jugador manda {sent / statsTimer / players / 1024f:0.0} kB/s " +
                $"y recibe {received / statsTimer / players / 1024f:0.0} kB/s; controles perdidos {lost}; " +
                $"{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):0} cuadros/s");
            statsTimer = 0f;
        }

        private SpawnPoint SpawnFor(byte id)
        {
            float yaw = player.State.FacingYaw;
            Vector2 offset = Offsets[(id - 1) % Offsets.Length];
            Vector3 local = new Vector3(offset.x, 0.05f, offset.y);
            Vector3 position = player.State.Position.ToUnity() + Quaternion.Euler(0f, yaw, 0f) * local;
            return new SpawnPoint(position.ToSimulation(), yaw);
        }

        private ICharacterCollision CreateBody(byte id, SpawnPoint spawn)
        {
            CharacterController template = player.Body;
            var body = new GameObject($"Jugador {id} (cuerpo en el servidor)").AddComponent<CharacterController>();
            body.enabled = false;
            body.height = template.height;
            body.radius = template.radius;
            body.center = template.center;
            body.stepOffset = template.stepOffset;
            body.slopeLimit = template.slopeLimit;
            body.skinWidth = template.skinWidth;
            body.minMoveDistance = template.minMoveDistance;
            body.transform.position = spawn.Position.ToUnity();
            body.enabled = true;
            foreach (CharacterController other in bodies.Values) Physics.IgnoreCollision(body, other);
            bodies[id] = body;
            return new UnityCharacterCollision(body);
        }

        private void RemoveBody(byte id)
        {
            if (!bodies.TryGetValue(id, out CharacterController body)) return;
            bodies.Remove(id);
            Destroy(body.gameObject);
        }
    }
}
