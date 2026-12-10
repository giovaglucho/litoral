using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Parador;
using Litoral.Client.Police;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// El servidor dentro de la build: usa la misma escena (para que los choques sean los mismos), apaga el jugador
    /// propio y le da a cada jugador conectado un cuerpo para chocar. Los cuerpos de los jugadores no chocan entre sí
    /// (cada cliente tampoco choca con los demás). F2: los jugadores aparecen en el Parador, el servidor lleva el rol de
    /// cada uno (el Paso y el pasamontañas, que no se pone en el Parador) y solo acepta viajes a las llegadas del Parador
    /// y de la Ciudad. Cada 5 s anota en el log cuántos son y cuánto se manda.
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
        private ServerHeist heist;
        private Litoral.Client.Heists.ShopHeistController shop;
        private string lastActor;

        private void Start()
        {
            Application.targetFrameRate = 120;
            player = FindAnyObjectByType<PlayerCharacter>();
            runner = FindAnyObjectByType<SimulationRunner>();
            // El jugador de la escena no juega: solo marca dónde aparecen los demás.
            player.enabled = false;
            player.Body.enabled = false;

            var monitor = FindAnyObjectByType<PassMonitor>();
            var roles = FindAnyObjectByType<PlayerRoleController>();
            var parador = FindAnyObjectByType<ParadorController>();
            RoleRules rules = null;
            if (monitor != null && roles != null)
            {
                rules = new RoleRules(roles.Settings.ToTuning(), new[] { monitor.Pass },
                    parador != null ? p => parador.InZone(p.ToUnity()) : null);
            }
            server = new NetServer(player.Tuning, (float)runner.Clock.TickDuration, rules)
            {
                SpawnFor = SpawnFor,
                CreateBody = CreateBody,
                RemoveBody = RemoveBody,
            };
            server.World.RespawnBelowY = player.RespawnBelowY;
            // F3 parte A: los jugadores chocan entre sí ("-sin-choques" los deja atravesarse, para comparar).
            server.World.BodyRadius = CommandLine.Has("-sin-choques") ? 0f : player.Body.radius;
            if (parador != null)
            {
                Vector3[] arrivals = parador.ArrivalPoints;
                server.World.TeleportAllowed = p =>
                {
                    foreach (Vector3 a in arrivals)
                    {
                        if ((p.ToUnity() - a).sqrMagnitude < 4f) return true;
                    }
                    return false;
                };
            }
            // Prueba: "-viajes-libres" deja viajar a cualquier lado (lo usan los títeres que arrancan en el kiosco).
            if (CommandLine.Has("-viajes-libres"))
            {
                server.World.TeleportAllowed = _ => true;
                Debug.Log("[Red] viajes libres (prueba)");
            }

            // F2 parte C: el golpe chico corre acá; el de la escena solo lo muestra (para los choques: puertas y gente).
            var shop = FindAnyObjectByType<Litoral.Client.Heists.ShopHeistController>();
            if (shop != null)
            {
                int seed = int.TryParse(CommandLine.Get("-semilla"), out int s) ? s : System.Environment.TickCount;
                // F3 parte E: el botín extra sale de la fama de cada ladrón (la lleva el servidor).
                server.World.Heist = new ServerHeist(shop.Layout, shop.Tuning, seed, p => server.World.Crews != null ? server.World.Crews.ExtraLootChance(p) : 0f);
                server.World.BagWidth = shop.Bag.StartWidth;
                server.World.BagHeight = shop.Bag.StartHeight;
                heist = server.World.Heist;
                heist.PlaceName = "el kiosco";
                this.shop = shop;
                shop.ShowServer(heist.State);
            }

            // F3 parte E: la fama por delitos, los grupos de hasta 3 y la visita con rastrillaje. "-visita-prueba S" acorta la
            // visita a S segundos (y el aviso, a un tercio) para verlo en un video.
            var fameController = FindAnyObjectByType<Litoral.Client.Fame.FameController>();
            if (fameController != null)
            {
                Litoral.Simulation.Groups.CrewTuning crew = fameController.CrewTuning;
                if (float.TryParse(CommandLine.Get("-visita-prueba"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float visit) && visit > 0f)
                {
                    crew.VisitSeconds = visit;
                    crew.VisitWarnSeconds = Mathf.Min(crew.VisitWarnSeconds, visit / 3f);
                    Debug.Log($"[Red] visita de prueba: {visit} s (aviso a {crew.VisitWarnSeconds:0} s)");
                }
                var crews = new ServerCrews(fameController.Tuning, crew);
                crews.Log += message => Debug.Log($"[Red] {message}");
                server.World.Crews = crews;
                Debug.Log($"[Red] fama por delitos, grupos de hasta {crew.MaxSize} y visita de {crew.VisitSeconds / 60f:0.#} min");
            }

            // F3 parte B: la comisaría (mesa de entradas con cupo, radio de la policía). "-cupo-policia N" achica el
            // cupo para probar "no hay cupo" con pocas ventanas.
            var desk = FindAnyObjectByType<Litoral.Client.Police.PoliceDesk>();
            if (desk != null)
            {
                Litoral.Simulation.Police.PoliceTuning police = desk.Settings.ToTuning();
                if (float.TryParse(CommandLine.Get("-barrera-prueba"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float barrierSeconds) && barrierSeconds > 0f)
                {
                    police.BarrierSeconds = barrierSeconds;
                    Debug.Log($"[Red] barrera de prueba: {barrierSeconds} s baja");
                }
                if (int.TryParse(CommandLine.Get("-cupo-policia"), out int slots) && slots > 0)
                {
                    police.Slots = slots;
                    Debug.Log($"[Red] cupo de policía de prueba: {slots}");
                }
                int policeSeed = int.TryParse(CommandLine.Get("-semilla"), out int ps) ? ps + 23 : System.Environment.TickCount;
                server.World.Police = new ServerPolice(police, desk.DeskPoint.ToSimulation(), policeSeed) { AlarmRadius = desk.Settings.AlarmRadius };
                // F3 parte D: la barrera del Paso (el poste, del lado de la Ciudad, junto a la baranda).
                if (monitor != null)
                {
                    server.World.Police.Barrier = PassBarrierView.Create(monitor.Pass);
                    Debug.Log($"[Red] barrera en {monitor.Pass.Name}: {police.BarrierSeconds} s baja, {police.BarrierCooldown} s de espera");
                }

                // F3 parte C: el arresto entre jugadores (rendirse, esposar, reducir, cortar, la entrega y el pago).
                var custodyController = FindAnyObjectByType<Litoral.Client.Custody.CustodyController>();
                if (custodyController != null)
                {
                    var arrests = new ServerArrests(police, custodyController.Tuning, policeSeed + 7);
                    arrests.Log += message => Debug.Log($"[Red] {message}");
                    arrests.Announce += message => server.Notice(message);
                    arrests.Radio += message => server.World.Police.Radio.Note(server.World.Now, message);
                    server.World.Arrests = arrests;
                    Debug.Log($"[Red] arresto entre jugadores: alcance {police.ReachDistance} m, esposar {police.CuffSeconds} s, reducir {police.ReduceSeconds} s, entrega {police.HandoverSeconds} s");
                }
                else Debug.Log("[Red] sin custodia en la escena: el servidor no lleva el arresto");
            }
            // Prueba: "-mochila-prueba 6x4" entra cada uno con una mochila comprada (rendido la conserva, reducido la pierde).
            string[] testBag = (CommandLine.Get("-mochila-prueba") ?? "").Split('x');
            if (testBag.Length == 2 && int.TryParse(testBag[0], out int bagW) && int.TryParse(testBag[1], out int bagH))
            {
                server.World.StartBagWidth = bagW;
                server.World.StartBagHeight = bagH;
                Debug.Log($"[Red] mochila de prueba: {bagW}x{bagH} para cada uno");
            }
            // Prueba: "-cuenta-prueba N" pone N pesos en la cuenta del banco de cada uno (para la coima).
            if (server.World.Arrests != null && int.TryParse(CommandLine.Get("-cuenta-prueba"), out int testBalance) && testBalance >= 0)
            {
                server.World.Arrests.TestBalance = testBalance;
                Debug.Log($"[Red] cuenta de prueba: {testBalance} en el banco para cada uno");
            }
            // Prueba: "-botin-prueba N" da N pesos en efectivo a cada uno al entrar (para ver el secuestro de la mochila).
            if (int.TryParse(CommandLine.Get("-botin-prueba"), out int testCash) && testCash > 0)
            {
                server.World.StartCash = testCash;
                Debug.Log($"[Red] botín de prueba: {testCash} en efectivo para cada uno");
            }

            server.PlayerLeft += (left, fell) => Debug.Log($"[Red] {left.Name} {(fell ? "cayó al desconectarse siendo ladrón" : "salió")}");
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
            // El jugador de la escena no ocupa lugar (el Parador lo mueve al arrancar y eso le vuelve a prender el cuerpo).
            if (player != null && player.Body.enabled) player.Body.enabled = false;
            server?.Poll();
            if (shop != null) shop.ShowServer(heist.State); // después de cada golpe el servidor arma un local nuevo
            string actor = heist?.Actor?.Name;
            if (actor != lastActor)
            {
                Debug.Log(actor != null ? $"[Red] golpe: ahora tiene el kiosco {actor}" : "[Red] golpe: nadie en el kiosco");
                lastActor = actor;
            }
            statsTimer += Time.unscaledDeltaTime;
            if (statsTimer < 5f || server == null) return;
            long sent = server.BytesSent - lastSent;
            long received = server.BytesReceived - lastReceived;
            lastSent = server.BytesSent;
            lastReceived = server.BytesReceived;
            int players = Mathf.Max(1, server.PlayerCount);
            int lost = 0;
            int refused = 0;
            foreach (ServerPlayer p in server.World.Players)
            {
                lost += p.LostInputs;
                refused += p.RefusedTeleports;
            }
            Debug.Log($"[Red] servidor: {server.PlayerCount} jugadores; por jugador manda {sent / statsTimer / players / 1024f:0.0} kB/s " +
                $"y recibe {received / statsTimer / players / 1024f:0.0} kB/s; controles perdidos {lost}; viajes rechazados {refused}; " +
                $"pedidos rechazados {server.RefusedRequests}; {Bags()}; " +
                $"{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):0} cuadros/s");
            statsTimer = 0f;
        }

        private string Bags()
        {
            var parts = new List<string>();
            foreach (ServerPlayer p in server.World.Players)
                parts.Add($"{p.Name} lleva {p.Bag.Cash} en efectivo y {p.Bag.Grid.CountExceptCash} objetos");
            return parts.Count == 0 ? "sin mochilas" : string.Join(", ", parts);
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
