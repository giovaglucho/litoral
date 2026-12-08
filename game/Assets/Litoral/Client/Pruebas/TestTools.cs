using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Inventory;
using Litoral.Client.Options;
using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Herramientas de prueba (Esc → Opciones → Pruebas, o -modo-prueba): doble clic en el mapa grande te lleva
    /// al lugar caminable más cercano y V vuela (WASD hacia donde mirás, Espacio sube, Ctrl o C baja,
    /// Shift más rápido). Al soltar V, baja al lugar caminable más cercano.
    /// </summary>
    public sealed class TestTools : MonoBehaviour
    {
        public const KeyCode FlyKey = KeyCode.V;

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private Litoral.Client.Map.BigMap map;
        [Tooltip("m/s volando")] [SerializeField] private float flySpeed = 12f;
        [Tooltip("multiplica la velocidad con Shift")] [SerializeField] private float fastFactor = 4f;
        [Tooltip("hasta qué distancia se busca dónde apoyar los pies (m)")] [SerializeField] private float searchRadius = 120f;

        private SafeSpots spots;

        public static TestTools Instance { get; private set; }

        /// <summary>Demo grabada: velocidad de vuelo que reemplaza a las teclas.</summary>
        public Vector3? DemoFly { get; set; }
        public bool On => GameOptions.TestTools;

        private void Awake()
        {
            Instance = this;
            spots = SafeSpots.Load();
            if (spots == null) Debug.LogWarning("[Litoral] Faltan los lugares seguros: correr tools/auditar-mapa.ps1");
        }

        private void Update()
        {
            if (player.Flying && !On)
            {
                Land();
                return;
            }
            if (!On) return;

            if (keyboard.Active && !ModalUi.Open && Input.GetKeyDown(FlyKey)) ToggleFlying();

            if (player.Flying)
                player.FlyVelocity = DemoFly ?? (keyboard.Active && !ModalUi.Open ? FlyVelocity() : Vector3.zero);
        }

        /// <summary>V: empieza a volar o aterriza.</summary>
        public void ToggleFlying()
        {
            if (player.Flying)
            {
                Land();
                return;
            }
            player.StartFlying();
            Say("VOLANDO", "WASD hacia donde mirás · Espacio sube · Ctrl baja · Shift rápido · V aterriza");
        }

        /// <summary>Lleva al personaje al lugar caminable más cercano a <paramref name="point"/>.</summary>
        public void TeleportNear(Vector3 point)
        {
            if (player.Flying) player.StopFlying(player.transform.position);
            Vector3 target = Ground(point);
            player.Teleport(target, player.State.FacingYaw);
            if (monitor != null) monitor.Teleport(target);
            Say("TELETRANSPORTE", $"Estás en {Mathf.RoundToInt(target.x)}, {Mathf.RoundToInt(target.z)}.");
        }

        private void Land()
        {
            Vector3 target = Ground(player.transform.position);
            player.StopFlying(target);
            if (monitor != null) monitor.Teleport(target);
            if (On) Say("ATERRIZASTE", "En el lugar caminable más cercano.");
        }

        private Vector3 Ground(Vector3 point)
        {
            if (spots != null && spots.Nearest(point, searchRadius, out Vector3 spot)) return spot;
            // Sin la tabla: el primer piso debajo (o el mismo punto si no hay nada).
            var from = new Vector3(point.x, 400f, point.z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 800f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : point;
        }

        private Vector3 FlyVelocity()
        {
            Transform view = Camera.main != null ? Camera.main.transform : player.transform;
            Vector3 move = view.forward * Axis(KeyCode.W, KeyCode.S) + view.right * Axis(KeyCode.D, KeyCode.A);
            float vertical = Axis(KeyCode.Space, KeyCode.LeftControl);
            if (Input.GetKey(KeyCode.C)) vertical -= 1f;
            move += Vector3.up * Mathf.Clamp(vertical, -1f, 1f);
            if (move.sqrMagnitude > 1f) move.Normalize();
            bool fast = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            return move * flySpeed * (fast ? fastFactor : 1f);
        }

        private void Say(string title, string text)
        {
            if (map != null) map.Say(title, text);
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
    }
}
