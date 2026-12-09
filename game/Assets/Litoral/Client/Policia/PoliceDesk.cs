using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Red;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Police;
using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// F3 parte B: la mesa de entradas de la comisaría en la ventana. Al lado de la mesa, el menú junto al objeto:
    /// "Anotarse de policía" (con el cupo), "Terminar el turno y cobrar" o "Cobrar lo pendiente". Lo pide al servidor,
    /// que decide; la ventana muestra la respuesta. La policía se juega en red: sin servidor, la mesa lo dice.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class PoliceDesk : MonoBehaviour
    {
        private struct Option
        {
            public PoliceRequestKind Kind;
            public string Label;
            public string Detail;
            public bool Enabled;
        }

        [SerializeField] private PoliceSettings settings;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [Tooltip("Dónde se para el que se anota, frente a la mesa")]
        [SerializeField] private Transform desk;
        [Tooltip("El agente de guardia, detrás de la mesa (el menú sale a su lado)")]
        [SerializeField] private Transform agent;

        /// <summary>F3 parte D: responder el llamado de refuerzo (desde donde esté).</summary>
        public const KeyCode ReinforceKey = KeyCode.R;

        private readonly MenuCursor cursor = new MenuCursor();
        private bool callShown;
        private readonly List<Option> options = new List<Option>();
        private PoliceTuning tuning;
        private ushort answersSeen;
        private int marksSeen;
        private float waitingSince = -100f;
        private Camera view;

        public static PoliceDesk Instance { get; private set; }

        public PoliceSettings Settings => settings;
        public PoliceTuning Tuning => tuning ??= settings.ToTuning();
        public Vector3 DeskPoint => desk.position;
        public Transform DeskTransform => desk;
        public Transform Agent => agent;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Lo que el servidor dice de la policía (null sin red).</summary>
        public static PoliceView View => NetClientHost.Instance != null && NetClientHost.Instance.Joined ? NetClientHost.Instance.Police : null;

        /// <summary>Al lado de la mesa (a la distancia con que el servidor atiende).</summary>
        public bool Near
        {
            get
            {
                Vector3 d = player.transform.position - desk.position;
                d.y = 0f;
                return d.magnitude <= Tuning.DeskDistance && Mathf.Abs(player.transform.position.y - desk.position.y) < 1.5f;
            }
        }

        private bool Waiting => Time.unscaledTime - waitingSince < 3f;

        /// <summary>F3 parte D: la Ciudad pide refuerzos y este jugador puede responder (vecino a cara descubierta, sin turno).</summary>
        public bool CallForMe
        {
            get
            {
                PoliceView police = View;
                PlayerRole role = roles != null ? roles.Role : null;
                return police != null && police.CallOpen && !police.OnDuty && police.PendingPay <= 0 && role != null &&
                    role.Role == CityRole.Neighbor && !role.MaskOn;
            }
        }

        /// <summary>F3 parte D: de turno por el refuerzo: segundos que le quedan al bono (0: sin bono).</summary>
        public float ReinforceLeft => View != null && View.OnDuty ? View.ReinforceLeft : 0f;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Pide algo en la mesa (el teclado o un títere).</summary>
        public void Use(PoliceRequestKind kind)
        {
            if (NetClientHost.Instance == null || !NetClientHost.Instance.Joined) return;
            NetClientHost.Instance.RequestPolice(kind);
            waitingSince = Time.unscaledTime;
        }

        private void Update()
        {
            PoliceView police = View;
            if (police != null && police.Marks.Count != marksSeen)
            {
                if (police.Marks.Count > marksSeen) Debug.Log($"[Red] marca de alarma en el mapa: {police.Marks[police.Marks.Count - 1].Place}");
                marksSeen = police.Marks.Count;
            }
            if (police != null && police.RequestsSeen != answersSeen)
            {
                answersSeen = police.RequestsSeen;
                waitingSince = -100f;
                Answer(police);
            }
            bool call = CallForMe;
            if (call && !callShown)
            {
                int bonus = Mathf.RoundToInt(Tuning.ReinforceBonus * 100f);
                Say("LA CIUDAD PIDE REFUERZOS", $"Hay pocos policías y sonó una alarma. R para responder: entrás de turno acá mismo y cobrás {bonus} % más por {Mathf.RoundToInt(Tuning.ReinforceMinutes)} min.", true);
                Debug.Log("[Red] la Ciudad pide refuerzos");
            }
            callShown = call;
            if (call && !Waiting && keyboard.Active && !keyboard.Frozen && !ModalUi.Open && Input.GetKeyDown(ReinforceKey)) Use(PoliceRequestKind.Reinforce);
            if (!Near || ModalUi.Open)
            {
                cursor.Reset();
                return;
            }
            Build(police);
            int index = cursor.Update(desk, options.Count);
            if (!keyboard.Active || keyboard.Frozen || !Input.GetKeyDown(MenuCursor.UseKey) || index >= options.Count) return;
            Option chosen = options[index];
            if (chosen.Enabled && !Waiting) Use(chosen.Kind);
        }

        /// <summary>Las opciones de la mesa ahora (lo que se puede o no, con el motivo).</summary>
        private void Build(PoliceView police)
        {
            options.Clear();
            if (police == null)
            {
                options.Add(new Option
                {
                    Kind = PoliceRequestKind.SignUp, Label = "Anotarse de policía",
                    Detail = "La policía se juega en red, con otros jugadores.", Enabled = false,
                });
                return;
            }
            if (police.OnDuty)
            {
                options.Add(new Option
                {
                    Kind = PoliceRequestKind.EndShift, Label = "Terminar el turno y cobrar",
                    Detail = "ganaste " + HudKit.Money(police.ShiftEarnings), Enabled = true,
                });
                return;
            }
            PlayerRole role = roles.Role;
            string reason = null;
            if (role == null || role.Role != CityRole.Neighbor || role.MaskOn) reason = "Solo se anotan vecinos, sin pasamontañas.";
            else if (police.PendingPay > 0) reason = "Antes, cobrá lo que te quedó del turno anterior.";
            else if (police.OnDutyCount >= police.Slots) reason = $"No hay cupo: ya hay {police.OnDutyCount} de {police.Slots} de turno.";
            options.Add(new Option
            {
                Kind = PoliceRequestKind.SignUp, Label = "Anotarse de policía",
                Detail = reason ?? $"{police.OnDutyCount} de {police.Slots} de turno", Enabled = reason == null,
            });
            if (police.PendingPay > 0)
            {
                options.Add(new Option
                {
                    Kind = PoliceRequestKind.Collect, Label = "Cobrar lo pendiente",
                    Detail = HudKit.Money(police.PendingPay), Enabled = true,
                });
            }
        }

        /// <summary>La respuesta del servidor, en un cartel.</summary>
        private void Answer(PoliceView police)
        {
            switch (police.LastRefusal)
            {
                case PoliceRefusal.None:
                    if (police.LastRequest == PoliceRequestKind.SignUp || police.LastRequest == PoliceRequestKind.Barrier) return; // lo dicen el rol y la barrera
                    if (police.LastRequest == PoliceRequestKind.Reinforce)
                    {
                        Say("RESPONDISTE EL LLAMADO", $"Estás de turno, con {Mathf.RoundToInt(Tuning.ReinforceBonus * 100f)} % más por {Mathf.RoundToInt(Tuning.ReinforceMinutes)} min. Tus cosas quedaron en la comisaría.", true);
                        return;
                    }
                    if (police.LastPaid > 0)
                    {
                        Say("COBRASTE " + HudKit.Money(police.LastPaid), police.PendingPay > 0
                            ? $"En efectivo, a la mochila. Te quedan {HudKit.Money(police.PendingPay)}: hacé lugar y volvé a cobrar."
                            : "Lo ganado en el turno, en efectivo a la mochila.", true);
                    }
                    else if (police.PendingPay > 0) Say("NO TE ENTRA LA PLATA", $"Quedan {HudKit.Money(police.PendingPay)} para cobrar: hacé lugar en la mochila.", false);
                    else Say("TURNO TERMINADO", "Esta vez no hubo nada para cobrar.", true);
                    break;
                case PoliceRefusal.TooFar: Say("ACERCATE A LA MESA", "La mesa de entradas atiende de cerca.", false); break;
                case PoliceRefusal.NotNeighbor: Say("SOLO VECINOS", "Para anotarte tenés que ser vecino y estar sin pasamontañas.", false); break;
                case PoliceRefusal.Full: Say("NO HAY CUPO", $"Ya hay {police.OnDutyCount} de {police.Slots} policías de turno. Probá más tarde.", false); break;
                case PoliceRefusal.Unpaid: Say("COBRÁ LO ANTERIOR", "Antes de otro turno, cobrá lo que te quedó del último.", false); break;
                case PoliceRefusal.NoRoom: Say("NO TE ENTRA LA PLATA", "Hacé lugar en la mochila y volvé a cobrar.", false); break;
                case PoliceRefusal.NothingToCollect: Say("NO HAY NADA PARA COBRAR", "", false); break;
                case PoliceRefusal.NoCall: Say("YA NO HACE FALTA", "La Ciudad ya no pide refuerzos.", false); break;
                case PoliceRefusal.BarrierFar: Say("ACERCATE AL POSTE", "La barrera se baja desde el poste.", false); break;
                case PoliceRefusal.BarrierWait: Say("TODAVÍA NO", "La barrera ya está baja o hay que esperar para volver a bajarla.", false); break;
            }
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        private void OnGUI()
        {
            if (!Near || ModalUi.Open || options.Count == 0) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            HudKit.Begin();
            Vector3 screen = view.WorldToScreenPoint(agent.position + Vector3.up * 1.7f);
            if (screen.z <= 0f) return;
            int blocked = 0;
            foreach (Option o in options) if (!o.Enabled) blocked++;
            Rect rect = ObjectMenu.Open(screen, "Mesa de entradas", options.Count, blocked);
            float y = ObjectMenu.FirstRow(rect);
            for (int i = 0; i < options.Count; i++)
            {
                Option o = options[i];
                string detail = Waiting && i == cursor.Index ? "esperando a la mesa…" : o.Detail;
                y = ObjectMenu.Row(rect, y, i == cursor.Index, o.Label, detail, o.Enabled);
            }
        }
    }
}
