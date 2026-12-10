using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Groups;
using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// F3 parte E, en la ventana: el grupo y la visita.
    /// - Al lado de otro jugador con el mismo rol (y sin otro menú), la E ofrece "Invitar al grupo".
    /// - Al que lo invitan le sale el menú para aceptar o rechazar (la rueda elige, la E contesta).
    /// - "Dejar el grupo" está en el menú de Esc.
    /// - Avisa quién entra y sale del grupo, el rastrillaje que se acerca y, al llegar a cero, si no era ladrón, lo lleva al
    ///   Parador (al ladrón lo lleva el parte).
    /// Todo lo decide el servidor (<see cref="ServerCrews"/>); acá solo se pide y se muestra.
    /// </summary>
    public sealed class CrewController : MonoBehaviour
    {
        private readonly MenuCursor answerCursor = new MenuCursor();
        private NetClientHost host;
        private PlayerCharacter player;
        private KeyboardMouseInput keyboard;
        private PlayerRoleController roles;
        private Litoral.Client.Custody.CustodyController custody;
        private Litoral.Client.Heists.ShopHeistController heist;
        private Litoral.Client.Parador.ParadorController parador;
        private CrewTuning tuning;
        private Camera view;
        private float sentAt = -100f;
        private ushort answeredSeen;
        private string lastMembers = "";
        private int lastSweeps;
        private bool warned;
        private bool lastMinute;
        private bool started;

        public static CrewController Instance { get; private set; }

        /// <summary>A quién se le ofrece "Invitar al grupo" ahora (0: a nadie) y su nombre.</summary>
        public byte TargetId { get; private set; }
        private string targetName;
        private Vector3 targetHead;

        /// <summary>Títere del golpe (F3 parte E): acepta solo las invitaciones.</summary>
        public bool AutoAccept { get; set; }

        /// <summary>Títere: "invitar:Nombre", "aceptar", "rechazar" o "dejar" (se consume en el próximo cuadro).</summary>
        public string PuppetCommand { get; set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        /// <summary>Lo que dice el servidor (null sin red o si el servidor no lleva grupos).</summary>
        public CrewView View => host != null && host.Joined ? host.Crew : null;

        /// <summary>Está en un grupo (para el menú de Esc).</summary>
        public bool InGroup => View != null && View.Members.Count > 1;

        public bool MenuOpen => TargetId != 0 || (View != null && View.InviteFrom != 0);

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            host = GetComponent<NetClientHost>();
            player = FindAnyObjectByType<PlayerCharacter>();
            keyboard = FindAnyObjectByType<KeyboardMouseInput>();
            roles = FindAnyObjectByType<PlayerRoleController>();
            custody = FindAnyObjectByType<Litoral.Client.Custody.CustodyController>();
            heist = FindAnyObjectByType<Litoral.Client.Heists.ShopHeistController>();
            parador = FindAnyObjectByType<Litoral.Client.Parador.ParadorController>();
            var fame = FindAnyObjectByType<Litoral.Client.Fame.FameController>();
            tuning = fame != null ? fame.CrewTuning : new CrewTuning();
        }

        /// <summary>Pide dejar el grupo (desde el menú de Esc).</summary>
        public void Leave()
        {
            if (!InGroup) return;
            host.RequestCrew(CrewRequestKind.Leave, 0);
            Debug.Log("[Red] grupo: deja el grupo");
        }

        private void Update()
        {
            CrewView crew = View;
            string puppet = PuppetCommand;
            PuppetCommand = null;
            if (crew == null || player == null) return;
            if (!started)
            {
                started = true;
                answeredSeen = crew.RequestsSeen;
                lastMembers = Members(crew);
                lastSweeps = crew.SweepCount;
            }
            Changes(crew);
            Visit(crew);
            bool keys = keyboard != null && keyboard.Active && !keyboard.Frozen && !ModalUi.Open;

            if (puppet == "dejar") Leave();

            // La invitación que le llegó: aceptar o rechazar.
            if (crew.InviteFrom != 0)
            {
                TargetId = 0;
                int index = answerCursor.Update("grupo", 2);
                bool chosen = keys && Input.GetKeyDown(MenuCursor.UseKey);
                if (puppet == "aceptar" || AutoAccept) { index = 0; chosen = true; }
                if (puppet == "rechazar") { index = 1; chosen = true; }
                if (chosen && Time.unscaledTime - sentAt > 0.5f)
                {
                    sentAt = Time.unscaledTime;
                    host.RequestCrew(index == 0 ? CrewRequestKind.Accept : CrewRequestKind.Reject, 0);
                    Debug.Log($"[Red] grupo: {(index == 0 ? "acepta" : "rechaza")} la invitación de {host.NameOf(crew.InviteFrom)}");
                }
                return;
            }
            answerCursor.Reset();

            FindTarget(crew, puppet);
            bool invite = TargetId != 0 && crew.InvitedTo != TargetId && keys && Input.GetKeyDown(MenuCursor.UseKey);
            if (puppet != null && puppet.StartsWith("invitar") && TargetId != 0) invite = true;
            if (!invite || Time.unscaledTime - sentAt < 0.5f) return;
            sentAt = Time.unscaledTime;
            host.RequestCrew(CrewRequestKind.Invite, TargetId);
            Debug.Log($"[Red] grupo: invita a {targetName}");
        }

        // ------------------------------------------------------------------ a quién invitar

        private void FindTarget(CrewView crew, string puppet)
        {
            TargetId = 0;
            string wanted = puppet != null && puppet.StartsWith("invitar:") ? puppet.Substring(8) : null;
            if (Blocked() || crew.GroupSize >= tuning.MaxSize) return;
            CityRole mine = roles != null && roles.Role != null ? roles.Role.Role : CityRole.None;
            if (mine == CityRole.Police) return; // de turno se juega solo (por ahora)
            float best = tuning.InviteDistance;
            Vector3 me = player.transform.position;
            foreach (NetClientHost.RemoteInfo other in host.Others)
            {
                if (other.Arrested || other.Detained || other.Police || crew.InGroup(other.Id) || crew.Grouped.Contains(other.Id)) continue;
                CityRole theirs = !other.InCity ? CityRole.None : other.Robber ? CityRole.Robber : CityRole.Neighbor;
                if (theirs != mine) continue;
                string name = host.NameOf(other.Id);
                if (wanted != null && name != wanted && !name.EndsWith(" " + wanted)) continue; // "invitar:ruth" encuentra a "Títere ruth"
                Vector3 d = other.Position - me;
                d.y = 0f;
                float distance = d.magnitude;
                if ((distance > best && wanted == null) || Mathf.Abs(other.Position.y - me.y) > 1.5f) continue;
                best = distance;
                TargetId = other.Id;
                targetName = name;
                targetHead = other.Position + Vector3.up * 1.7f;
            }
        }

        /// <summary>Otro menú manda (arresto, barrera, mesa de entradas, un mueble) o no está libre.</summary>
        private bool Blocked()
        {
            if (ModalUi.Open) return true;
            if (custody != null && custody.State != null && custody.State.Status != Litoral.Simulation.Custody.CustodyStatus.Free) return true;
            var arrest = Litoral.Client.Police.ArrestController.Instance;
            if (arrest != null && arrest.MenuOpen) return true;
            var barrier = Litoral.Client.Police.PassBarrierView.Instance;
            if (barrier != null && barrier.MenuOpen) return true;
            var desk = Litoral.Client.Police.PoliceDesk.Instance;
            if (desk != null && desk.Near) return true;
            return heist != null && heist.State != null && !heist.State.Menu.IsEmpty;
        }

        // ------------------------------------------------------------------ avisos

        private void Changes(CrewView crew)
        {
            string members = Members(crew);
            if (members != lastMembers)
            {
                string[] before = lastMembers.Length > 0 ? lastMembers.Split(',') : new string[0];
                string[] now = members.Length > 0 ? members.Split(',') : new string[0];
                lastMembers = members;
                Debug.Log($"[Red] grupo: ahora [{members}]");
                if (now.Length == 0) Say("SIN GRUPO", before.Length > 0 && System.Array.IndexOf(before, host.Id.ToString()) >= 0 && crew.LastRequest == CrewRequestKind.Leave
                    ? "Dejaste el grupo: ahora jugás solo." : "Se deshizo el grupo: ahora jugás solo.", false);
                else if (before.Length == 0)
                {
                    string others = OthersNames(crew);
                    Say($"GRUPO {crew.GroupSize}/{tuning.MaxSize}", $"Jugás con {others}. Sus nombres salen en verde y los ves en el mapa.", true);
                }
                else if (now.Length > before.Length) Say($"GRUPO {crew.GroupSize}/{tuning.MaxSize}", $"Ahora jugás con {OthersNames(crew)}.", true);
                else Say($"GRUPO {crew.GroupSize}/{tuning.MaxSize}", $"Alguien dejó el grupo. Ahora jugás con {OthersNames(crew)}.", false);
            }
            if (crew.RequestsSeen != answeredSeen)
            {
                answeredSeen = crew.RequestsSeen;
                if (crew.LastRefusal != CrewRefusal.None && crew.LastRequest == CrewRequestKind.Invite)
                    Say("NO SE PUDO INVITAR", Refusal(crew.LastRefusal), false);
                if (crew.LastRefusal == CrewRefusal.None && crew.LastRequest == CrewRequestKind.Invite)
                    Say("INVITACIÓN ENVIADA", crew.InvitedTo != 0 ? $"Esperá a que {host.NameOf(crew.InvitedTo)} conteste." : "Esperá la respuesta.", true);
                if (crew.LastRefusal != CrewRefusal.None && crew.LastRequest == CrewRequestKind.Accept)
                    Say("NO SE PUDO ENTRAR", Refusal(crew.LastRefusal), false);
            }
        }

        /// <summary>El reloj de la visita: avisos a los 5 minutos y al último; al llegar a cero, al Parador.</summary>
        private void Visit(CrewView crew)
        {
            if (!crew.InCity)
            {
                warned = false;
                lastMinute = false;
            }
            else
            {
                if (!warned && crew.VisitLeft <= crew.VisitWarnSeconds && crew.VisitLeft > 0)
                {
                    warned = true;
                    string left = crew.VisitLeft >= 60 && crew.VisitLeft % 60 == 0 ? $"{crew.VisitLeft / 60} min" : $"{crew.VisitLeft / 60}:{crew.VisitLeft % 60:00}";
                    Say("SALÍ DE LA CIUDAD", $"Rastrillaje en {left}: si te agarra adentro, siendo ladrón caés.", false);
                }
                if (!lastMinute && crew.VisitLeft <= crew.LastSeconds && crew.VisitLeft > 0)
                {
                    lastMinute = true;
                    Say(crew.LastSeconds >= 60 ? "ÚLTIMO MINUTO" : "SE VIENE EL RASTRILLAJE", "Salí por el Paso ya.", false);
                }
            }
            if (crew.SweepCount == lastSweeps) return;
            lastSweeps = crew.SweepCount;
            bool robber = roles != null && roles.Role != null && roles.Role.IsRobber;
            Debug.Log($"[Red] rastrillaje: se terminó la visita ({(robber ? "ladrón: cae" : "vuelve al Parador")})");
            if (robber) return; // el parte lo lleva
            Say("RASTRILLAJE", "Se terminó tu visita a la Ciudad: volvés al Parador con lo que tenés.", false);
            if (parador != null) parador.StartTravel(Litoral.Simulation.Parador.TravelDestination.Parador);
        }

        private static string Refusal(CrewRefusal refusal)
        {
            switch (refusal)
            {
                case CrewRefusal.TooFar: return "Acercate más.";
                case CrewRefusal.OtherRole: return "Solo se juega en grupo con el mismo rol (y la policía juega sola).";
                case CrewRefusal.HasGroup: return "Ya está en otro grupo.";
                case CrewRefusal.Full: return "El grupo ya está completo.";
                case CrewRefusal.Pending: return "Ya tiene otra invitación esperando.";
                case CrewRefusal.NoInvite: return "La invitación se venció.";
                default: return "No hay a quién.";
            }
        }

        private string Members(CrewView crew) => crew.Members.Count > 1 ? string.Join(",", crew.Members) : "";

        private string OthersNames(CrewView crew)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (byte id in crew.Members) if (id != host.Id) names.Add(host.NameOf(id));
            if (names.Count <= 1) return names.Count == 1 ? names[0] : "nadie";
            return string.Join(", ", names.GetRange(0, names.Count - 1)) + " y " + names[names.Count - 1];
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            CrewView crew = View;
            if (crew == null || ModalUi.Open || player == null) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            if (crew.InviteFrom != 0)
            {
                Vector3 anchor = player.transform.position + Vector3.up * 2.1f;
                foreach (NetClientHost.RemoteInfo other in host.Others)
                {
                    if (other.Id == crew.InviteFrom) anchor = other.Position + Vector3.up * 1.7f;
                }
                Vector3 at = view.WorldToScreenPoint(anchor);
                if (at.z <= 0f) at = new Vector3(Screen.width * 0.5f, Screen.height * 0.55f, 1f);
                HudKit.Begin();
                Rect answer = ObjectMenu.Open(at, $"{host.NameOf(crew.InviteFrom)} te invita", 2);
                float y = ObjectMenu.FirstRow(answer);
                y = ObjectMenu.Row(answer, y, answerCursor.Index == 0, "Entrar al grupo", "jugás con él; la fama arranca según cuántos son", true);
                ObjectMenu.Row(answer, y, answerCursor.Index == 1, "Rechazar", $"{Mathf.CeilToInt(crew.InviteLeft)} s para contestar", true);
                return;
            }
            if (TargetId == 0) return;
            Vector3 screen = view.WorldToScreenPoint(targetHead);
            if (screen.z <= 0f) return;
            HudKit.Begin();
            bool waiting = crew.InvitedTo == TargetId;
            Rect rect = ObjectMenu.Open(screen, targetName, 1, waiting ? 1 : 0);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, "Invitar al grupo",
                waiting ? "invitación enviada: esperando respuesta" : $"grupo {crew.GroupSize + 1}/{tuning.MaxSize}", !waiting);
        }
    }
}
