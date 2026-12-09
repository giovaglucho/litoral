using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;
using UnityEngine;

namespace Litoral.Client.Roles
{
    /// <summary>
    /// Conecta el rol del jugador (<see cref="PlayerRole"/>, en la simulación) con la escena:
    /// los cruces del Paso, la tecla del pasamontañas y lo que se ve en el personaje.
    /// Deja armado el aviso que muestra la pantalla.
    /// </summary>
    public sealed class PlayerRoleController : MonoBehaviour
    {
        public const KeyCode MaskKey = KeyCode.P;

        [SerializeField] private PlayerCharacter player;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private RoleSettings settings;
        [SerializeField] private BalaclavaView balaclava;
        [SerializeField] private KeyboardMouseInput keyboard;
        [Tooltip("El Parador (zona segura: ahí no se puede poner el pasamontañas)")]
        [SerializeField] private Litoral.Client.Parador.ParadorController parador;

        private PlayerRole role;

        public PlayerRole Role => role;
        public RoleSettings Settings => settings;
        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Para pruebas y la demo: mantener la tecla del pasamontañas sin teclado.</summary>
        public bool ForceHoldMask { get; set; }

        private void OnEnable() => monitor.Crossed += OnCrossed;

        private void OnDisable() => monitor.Crossed -= OnCrossed;

        private void Update()
        {
            if (role == null)
            {
                role = new PlayerRole(settings.ToTuning(), monitor.InCity);
                balaclava.SetWorn(role.MaskOn);
            }

            bool holding = ForceHoldMask || (keyboard.Active && Input.GetKey(MaskKey));
            if (holding && !role.MaskOn && parador != null && parador.BlocksMask) holding = false; // zona segura
            RoleEvent e = role.Tick(holding, player.State.Velocity.HorizontalLength, Time.deltaTime);
            switch (e)
            {
                case RoleEvent.BecameRobber:
                    balaclava.SetWorn(true);
                    Say("AHORA SOS LADRÓN", "Lo dejás de ser solo saliendo de la Ciudad.");
                    break;
                case RoleEvent.MaskOn:
                    balaclava.SetWorn(true);
                    if (!role.InCity) Say("PASAMONTAÑAS PUESTO", "En el Cordón no hay roles. Si entrás así a la Ciudad, entrás como ladrón.");
                    break;
                case RoleEvent.MaskOff:
                    balaclava.SetWorn(false);
                    if (role.IsRobber) Say("SEGUÍS SIENDO LADRÓN", "Sacarte el pasamontañas no alcanza: tenés que salir de la Ciudad.");
                    break;
            }
        }

        /// <summary>
        /// En red (F2 parte C): el rol lo decide el servidor. Si la ventana quedó distinta (por ejemplo, se soltó la tecla
        /// justo cuando acá se completaba), toma el del servidor.
        /// </summary>
        public void SyncFromServer(bool inCity, bool maskOn, bool robber, bool police = false)
        {
            if (role == null || (role.MaskInProgress && police == role.IsPolice)) return;
            if (role.InCity == inCity && role.MaskOn == maskOn && role.IsRobber == robber && role.IsPolice == police) return;
            bool wasRobber = role.IsRobber;
            bool wasPolice = role.IsPolice;
            role.Restore(inCity, maskOn, robber, police);
            balaclava.SetWorn(maskOn);
            if (robber && !wasRobber) Say("AHORA SOS LADRÓN", "Lo dejás de ser solo saliendo de la Ciudad.");
            if (police && !wasPolice) Say("ESTÁS DE TURNO", "Sos policía hasta que termines el turno en la mesa de entradas o salgas de la Ciudad.");
            if (!police && wasPolice) Say("TERMINÓ TU TURNO", "Volviste a ser vecino; tus cosas, de vuelta en la mochila.");
            Debug.Log($"[Red] el rol se acomodó al del servidor: {(police ? "policía" : robber ? "ladrón" : inCity ? "vecino" : "sin rol")}");
        }

        private void OnCrossed(PassCrossingKind kind, string passName)
        {
            if (role == null) return;
            if (kind == PassCrossingKind.LeftCity)
            {
                bool wasRobber = role.IsRobber;
                role.LeaveCity();
                Say("SALISTE DE LA CIUDAD", wasRobber
                    ? $"Cruzaste {passName}: ya no sos ladrón. En el Cordón no hay roles."
                    : $"Cruzaste {passName}: estás en el Cordón. Acá no hay roles.");
            }
            else if (kind == PassCrossingKind.EnteredCity)
            {
                RoleEvent e = role.EnterCity();
                Say("ENTRASTE A LA CIUDAD", e == RoleEvent.BecameRobber
                    ? "Con el pasamontañas puesto: entrás como ladrón."
                    : "A cara descubierta: sos vecino. Ponete el pasamontañas (P) para robar.");
            }
        }

        private void Say(string title, string text)
        {
            MessageTitle = title;
            MessageText = text;
            MessageTime = Time.time;
        }
    }
}
