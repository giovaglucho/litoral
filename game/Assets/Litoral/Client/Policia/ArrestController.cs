using Litoral.Client.Banking;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Red;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// F3 parte C: el arresto en la ventana (en red; lo decide el servidor). Al lado de otro jugador, el menú junto a él con
    /// lo que se puede hacer manteniendo E: el policía esposa al rendido o reduce al que no se rinde (pegado, más largo); un
    /// ladrón le corta el arresto a un esposado. El policía grita "¡rendite!" con F. Muestra lo que le pasa a cada uno
    /// (carteles y la franja de estado) y, al caer preso, el parte. Lo agrega <see cref="NetClientHost"/>.
    /// </summary>
    [DefaultExecutionOrder(11)]
    public sealed class ArrestController : MonoBehaviour
    {
        public const KeyCode OrderKey = KeyCode.F;

        /// <summary>m de más sobre el alcance en que ya se ve el menú (para ir acercándose).</summary>
        private const float MenuMargin = 1.2f;

        private NetClientHost host;
        private PlayerCharacter player;
        private KeyboardMouseInput keyboard;
        private PlayerRoleController roles;
        private CustodyController custody;
        private PoliceTuning tuning;
        private ushort newsSeen;
        private float mismatchSince = -1f;
        private bool orderPending;
        private BankController bank;
        private int reportedBalance = -1;
        private int offer;
        private float bribeSentAt = -100f;
        private readonly MenuCursor bribeCursor = new MenuCursor();
        private ArrestKind loggedDoing;
        private ArrestKind loggedSuffering;
        private Camera view;

        public static ArrestController Instance { get; private set; }

        /// <summary>El otro jugador del menú (0: ninguno), qué se le puede hacer y cómo se lo describe.</summary>
        public byte TargetId { get; private set; }
        public ArrestKind TargetKind { get; private set; }
        private Vector3 targetHead;
        private string targetName;
        private string targetDetail;
        private bool targetInReach;

        /// <summary>Hay un jugador al lado con el menú del arresto o el de la coima (manda sobre el menú del local).</summary>
        public bool MenuOpen => TargetId != 0 || BribeMenu != BribeSide.None;

        private enum BribeSide { None, Offer, Answer }

        /// <summary>F3 parte D: el menú de la coima: el esposado ofrece, el policía contesta.</summary>
        private BribeSide BribeMenu
        {
            get
            {
                ArrestView arrest = View;
                if (arrest == null || custody == null || custody.State == null || ModalUi.Open || Tuning == null) return BribeSide.None;
                if (arrest.BribeFrom != 0 && roles.Role != null && roles.Role.IsPolice) return BribeSide.Answer;
                if (custody.State.Status == CustodyStatus.Detained && arrest.Status == CustodyStatus.Detained && arrest.DetainedBy != 0) return BribeSide.Offer;
                return BribeSide.None;
            }
        }

        /// <summary>F3 parte D, títeres: "coima=N" ofrece N; "coima=aceptar" o "coima=rechazar" contesta.</summary>
        public string PuppetBribe { get; set; }

        /// <summary>Los títeres: mantener E sobre el otro y gritar "¡rendite!".</summary>
        public bool PuppetHold { get; set; }
        public bool PuppetOrder { get; set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        private PoliceTuning Tuning => tuning ??= PoliceDesk.Instance != null ? PoliceDesk.Instance.Tuning : null;
        private float Reach => Tuning != null && Tuning.ReachDistance > 0f ? Tuning.ReachDistance : 1.8f;
        private ArrestView View => host != null ? host.Arrest : null;

        /// <summary>Para el comando de este tick: mantiene E sobre el jugador del menú.</summary>
        public bool HeldForCommand =>
            TargetKind != ArrestKind.None && (PuppetHold || (keyboard != null && keyboard.Active && Input.GetKey(MenuCursor.UseKey)));

        /// <summary>Para el comando de este tick: gritó "¡rendite!" (se manda una vez).</summary>
        public bool TakeOrder()
        {
            bool order = orderPending;
            orderPending = false;
            return order;
        }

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
            custody = FindAnyObjectByType<CustodyController>();
            bank = FindAnyObjectByType<BankController>();
        }

        private void Update()
        {
            ArrestView arrest = View;
            if (arrest == null || host == null || !host.Joined || custody == null || custody.State == null) return;
            if (arrest.Doing != loggedDoing || arrest.Suffering != loggedSuffering)
            {
                Debug.Log($"[Red] arresto: haciendo {arrest.Doing} a {arrest.DoingTo} ({arrest.DoingProgress:0.00}); le hacen {arrest.Suffering} ({arrest.SufferingProgress:0.00}) t={Time.time:0.00}");
                loggedDoing = arrest.Doing;
                loggedSuffering = arrest.Suffering;
            }
            ReportBalance();
            News(arrest);
            SyncCustody(arrest);
            Bribe(arrest);
            FindTarget();
            bool police = roles.Role != null && roles.Role.IsPolice;
            if (police && (PuppetOrder || (keyboard.Active && !ModalUi.Open && Input.GetKeyDown(OrderKey))))
            {
                orderPending = true;
                Debug.Log("[Red] arresto: ¡rendite!");
            }
            PuppetOrder = false;
        }

        // ------------------------------------------------------------------ la coima (F3 parte D)

        /// <summary>El saldo de la cuenta lo lleva la ventana hasta F4: se le informa al servidor cada vez que cambia.</summary>
        private void ReportBalance()
        {
            int balance = bank != null && bank.State != null && bank.State.Account.IsOpen ? bank.State.Account.Balance : 0;
            if (balance == reportedBalance) return;
            reportedBalance = balance;
            host.RequestArrest(ArrestRequestKind.Balance, balance);
        }

        private void Bribe(ArrestView arrest)
        {
            string puppet = PuppetBribe;
            PuppetBribe = null;
            BribeSide side = BribeMenu;
            if (side == BribeSide.None)
            {
                bribeCursor.Reset();
                offer = 0;
                return;
            }
            bool keys = keyboard != null && keyboard.Active && !ModalUi.Open;
            if (side == BribeSide.Answer)
            {
                int index = bribeCursor.Update("coima", 2);
                bool chosen = keys && Input.GetKeyDown(MenuCursor.UseKey);
                if (puppet == "aceptar") { index = 0; chosen = true; }
                if (puppet == "rechazar") { index = 1; chosen = true; }
                if (!chosen || Time.unscaledTime - bribeSentAt < 1f) return;
                bribeSentAt = Time.unscaledTime;
                host.RequestArrest(index == 0 ? ArrestRequestKind.Accept : ArrestRequestKind.Reject, 0);
                Debug.Log($"[Red] coima: {(index == 0 ? "acepta" : "rechaza")} {arrest.BribeOffer} de {host.NameOf(arrest.BribeFrom)}");
                return;
            }
            int min = BribeRules.MinOffer(Tuning, arrest.BribeLast);
            int max = BribeRules.MaxOffer(Tuning, arrest.Balance);
            if (offer < min) offer = min;
            if (keys)
            {
                float wheel = MenuCursor.Wheel;
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow) || wheel > 0f) offer += Tuning.BribeStep;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.DownArrow) || wheel < 0f) offer -= Tuning.BribeStep;
            }
            offer = Mathf.Clamp(offer, min, Mathf.Max(min, max));
            bool send = keys && Input.GetKeyDown(MenuCursor.UseKey);
            if (puppet != null && int.TryParse(puppet, out int amount))
            {
                offer = amount;
                send = true;
            }
            if (!send || OfferBlocked(arrest, min, max) != null || Time.unscaledTime - bribeSentAt < 1f) return;
            bribeSentAt = Time.unscaledTime;
            host.RequestArrest(ArrestRequestKind.Offer, offer);
            Debug.Log($"[Red] coima: ofrece {offer} (en la cuenta {arrest.Balance})");
        }

        /// <summary>Por qué no se puede ofrecer ahora (null: se puede).</summary>
        private string OfferBlocked(ArrestView arrest, int min, int max)
        {
            if (arrest.BribeAmount > 0) return $"esperando respuesta ({Mathf.CeilToInt(arrest.BribeLeft)} s)";
            if (arrest.BribeOffersLeft <= 0) return "ya no podés ofrecer más en este arresto";
            if (max < min) return arrest.BribeLast > 0 ? $"para subir la oferta necesitás {HudKit.Money(min)} en la cuenta"
                : $"necesitás al menos {HudKit.Money(Tuning.BribeStep)} en la cuenta del banco";
            if (offer > max) return "no te alcanza la cuenta";
            return null;
        }

        // ------------------------------------------------------------------ lo que dice el servidor

        /// <summary>
        /// El estado frente a la ley lo decide el servidor. Esposado o liberado se toma ya; levantar o bajar las manos la
        /// ventana lo adelanta (mismas reglas), así que solo se corrige si no coincide por más de medio segundo más la demora.
        /// </summary>
        private void SyncCustody(ArrestView arrest)
        {
            RobberCustody state = custody.State;
            if (state.InReport || arrest.Status == CustodyStatus.Cuffed || arrest.Status == CustodyStatus.Fallen)
            {
                mismatchSince = -1f;
                return;
            }
            if (arrest.Status == CustodyStatus.Detained || state.Status == CustodyStatus.Detained)
            {
                custody.Mirror(arrest.Status, arrest.HandoverLeft);
                mismatchSince = -1f;
                return;
            }
            if (state.Status == arrest.Status || state.HoldInProgress)
            {
                mismatchSince = -1f;
                return;
            }
            if (mismatchSince < 0f) mismatchSince = Time.unscaledTime;
            if (Time.unscaledTime - mismatchSince < 0.5f + host.RoundTripMs / 1000f) return;
            custody.Mirror(arrest.Status, 0f);
            mismatchSince = -1f;
        }

        private void News(ArrestView arrest)
        {
            foreach (ArrestNews n in arrest.News)
            {
                if (n.Number <= newsSeen) continue;
                newsSeen = n.Number;
                Show(n);
            }
        }

        private void Show(ArrestNews n)
        {
            Debug.Log($"[Red] arresto: {n.Kind} {n.Other} {n.Other2} {n.Amount}");
            int handover = Tuning != null ? Mathf.RoundToInt(Tuning.HandoverSeconds) : 10;
            int bonus = Tuning != null ? Mathf.RoundToInt(Tuning.OrderBonus * 100f) : 20;
            switch (n.Kind)
            {
                case ArrestNewsKind.OrderGiven:
                    if (n.Amount > 0) Say("¡RENDITE!", n.Amount == 1
                        ? $"Te escuchó un ladrón: si lo esposás pronto, el arresto paga {bonus} % más."
                        : $"Te escucharon {n.Amount} ladrones: si los esposás pronto, el arresto paga {bonus} % más.", true);
                    else Say("¡RENDITE!", "No había ningún ladrón cerca para escucharte.", false);
                    break;
                case ArrestNewsKind.OrderReceived:
                    Say("¡RENDITE!", $"{n.Other} te ordena que te rindas. Mantené X: rendido conservás el equipo; si te reduce, lo perdés.", false);
                    break;
                case ArrestNewsKind.DetainedSomeone:
                    Say($"ESPOSASTE A {n.Other.ToUpperInvariant()}", $"Lo entregás en {handover} s. Cuidalo: otro ladrón le puede cortar el arresto.", true);
                    break;
                case ArrestNewsKind.Detained:
                    Say("ESPOSADO", $"Te esposó {n.Other}. En {handover} s caés preso, salvo que un compañero te corte el arresto.", false);
                    break;
                case ArrestNewsKind.ArrestPaid:
                    Say($"ARRESTO: +{HudKit.Money(n.Amount)}", n.Bonus
                        ? $"Entregaste a {n.Other}, con el \"¡rendite!\" (+{bonus} %). Se cobra al terminar el turno."
                        : $"Entregaste a {n.Other}. Se cobra al terminar el turno, en la mesa de entradas.", true);
                    break;
                case ArrestNewsKind.Arrested:
                    if (n.Report == null) break;
                    n.Report.Officer = n.Other;
                    custody.ShowNetReport(n.Report);
                    break;
                case ArrestNewsKind.CutFree:
                    Say("¡TE SACARON LAS ESPOSAS!", $"{n.Other} te cortó el arresto: corré.", true);
                    break;
                case ArrestNewsKind.CutDone:
                    Say("CORTASTE EL ARRESTO", $"Le sacaste las esposas a {n.Other}.", true);
                    break;
                case ArrestNewsKind.CutLost:
                    Say("TE CORTARON EL ARRESTO", $"{n.Other2} le sacó las esposas a {n.Other}.", false);
                    break;
                case ArrestNewsKind.Escaped:
                    Say("SE TE ESCAPÓ", $"{n.Other} se alejó mientras lo reducías: hay que estar pegado hasta el final.", false);
                    break;
                case ArrestNewsKind.GotAway:
                    Say("TE ZAFASTE", $"{n.Other} te quería reducir y te alejaste a tiempo.", true);
                    break;
                case ArrestNewsKind.BribeOffered:
                    Say("TE OFRECEN COIMA", $"{n.Other} te ofrece {HudKit.Money(n.Amount)}. Si aceptás, lo soltás con todo y la coima se suma al turno.", true);
                    break;
                case ArrestNewsKind.BribeTaken:
                    Say($"COIMA: +{HudKit.Money(n.Amount)}", $"Soltaste a {n.Other}. Se cobra al terminar el turno, con lo demás.", true);
                    break;
                case ArrestNewsKind.BribePaid:
                    if (bank != null && bank.State != null) bank.State.Account.Withdraw(n.Amount);
                    Say("¡ARREGLADO!", $"{n.Other} aceptó {HudKit.Money(n.Amount)} de tu cuenta: te soltó y conservás todo.", true);
                    break;
                case ArrestNewsKind.BribeRejected:
                    Say(n.Bonus ? "NO TE CONTESTÓ" : "RECHAZÓ LA COIMA", View != null && View.BribeOffersLeft > 0
                        ? $"{n.Other} no la tomó: sigue la entrega. Podés ofrecer otra vez, más."
                        : $"{n.Other} no la tomó: sigue la entrega.", false);
                    break;
            }
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        // ------------------------------------------------------------------ el menú junto al otro jugador

        private void FindTarget()
        {
            TargetId = 0;
            TargetKind = ArrestKind.None;
            if (BribeMenu != BribeSide.None) return;
            if (custody.State.Status != CustodyStatus.Free || roles.Role == null || ModalUi.Open) return;
            bool police = roles.Role.IsPolice;
            bool robber = roles.Role.IsRobber && !police;
            if (!police && !robber) return;
            float best = Reach + MenuMargin;
            Vector3 me = player.transform.position;
            foreach (NetClientHost.RemoteInfo other in host.Others)
            {
                if (other.Arrested) continue;
                Vector3 d = other.Position - me;
                d.y = 0f;
                float distance = d.magnitude;
                if (distance > best || Mathf.Abs(other.Position.y - me.y) > 1.5f) continue;
                CustodyStatus status = other.Detained ? CustodyStatus.Detained : other.Surrendered ? CustodyStatus.Surrendered : CustodyStatus.Free;
                ArrestKind kind = ArrestRules.KindFor(police, robber, true, other.Robber && !other.Police, status);
                bool info = police && other.Detained;
                if (kind == ArrestKind.None && !info) continue;
                best = distance;
                TargetId = other.Id;
                TargetKind = kind;
                targetHead = other.Position + Vector3.up * 1.7f;
                targetName = host.NameOf(other.Id);
                targetInReach = distance <= Reach;
                targetDetail = Detail(kind, info);
            }
        }

        private string Detail(ArrestKind kind, bool info)
        {
            if (info) return "esposado: esperá la entrega";
            if (!targetInReach) return "acercate más";
            switch (kind)
            {
                case ArrestKind.Cuff: return "rendido: mantené E";
                case ArrestKind.Reduce: return "no se rindió: pegate y mantené E";
                case ArrestKind.Cut: return "esposado: mantené E";
                default: return "";
            }
        }

        private static string Label(ArrestKind kind, bool info)
        {
            if (info) return "Esposado";
            switch (kind)
            {
                case ArrestKind.Cuff: return "Esposar";
                case ArrestKind.Reduce: return "Reducir";
                case ArrestKind.Cut: return "Cortar el arresto";
                default: return "";
            }
        }

        // ------------------------------------------------------------------ la franja de estado

        /// <summary>
        /// Lo que dura y hay que ver arriba (para la franja de <see cref="GameHud"/>): esposado esperando la entrega, lo que
        /// le están haciendo, lo que está haciendo o la orden de rendirse. False si no hay nada.
        /// </summary>
        public bool StatusLine(out string text, out float progress)
        {
            text = null;
            progress = -1f;
            ArrestView arrest = View;
            if (arrest == null || custody == null || custody.State == null || custody.State.InReport) return false;
            float handover = Tuning != null && Tuning.HandoverSeconds > 0f ? Tuning.HandoverSeconds : 10f;
            if (arrest.BribeFrom != 0 && roles.Role != null && roles.Role.IsPolice)
            {
                text = $"{host.NameOf(arrest.BribeFrom).ToUpperInvariant()} TE OFRECE {HudKit.Money(arrest.BribeOffer)} · {Mathf.CeilToInt(arrest.BribeOfferLeft)} s";
                progress = Tuning != null && Tuning.BribeAnswerSeconds > 0f ? Mathf.Clamp01(1f - arrest.BribeOfferLeft / Tuning.BribeAnswerSeconds) : -1f;
                return true;
            }
            if (custody.State.Status == CustodyStatus.Detained && arrest.BribeAmount > 0)
            {
                text = $"OFRECISTE {HudKit.Money(arrest.BribeAmount)} · ESPERANDO A {host.NameOf(arrest.DetainedBy).ToUpperInvariant()}";
                progress = Tuning != null && Tuning.BribeAnswerSeconds > 0f ? Mathf.Clamp01(1f - arrest.BribeLeft / Tuning.BribeAnswerSeconds) : -1f;
                return true;
            }
            if (custody.State.Status == CustodyStatus.Detained)
            {
                if (arrest.Suffering == ArrestKind.Cut)
                {
                    text = $"{host.NameOf(arrest.SufferingFrom).ToUpperInvariant()} TE ESTÁ SACANDO LAS ESPOSAS";
                    progress = arrest.SufferingProgress;
                    return true;
                }
                text = $"ESPOSADO · TE ENTREGAN EN {Mathf.CeilToInt(arrest.HandoverLeft)} s";
                progress = Mathf.Clamp01(1f - arrest.HandoverLeft / handover);
                return true;
            }
            if (arrest.Suffering == ArrestKind.Reduce || arrest.Suffering == ArrestKind.Cuff)
            {
                text = arrest.Suffering == ArrestKind.Reduce ? "TE ESTÁN REDUCIENDO: ¡ALEJATE!" : "TE ESTÁN ESPOSANDO";
                progress = arrest.SufferingProgress;
                return true;
            }
            if (arrest.Doing != ArrestKind.None)
            {
                string name = host.NameOf(arrest.DoingTo).ToUpperInvariant();
                text = arrest.Doing == ArrestKind.Cuff ? $"ESPOSANDO A {name}"
                    : arrest.Doing == ArrestKind.Reduce ? $"REDUCIENDO A {name}" : $"SACÁNDOLE LAS ESPOSAS A {name}";
                progress = arrest.DoingProgress;
                return true;
            }
            if (arrest.OrderLeft > 0f && custody.State.Status == CustodyStatus.Free && roles.Role != null && roles.Role.IsRobber)
            {
                text = $"¡RENDITE! · TE LO ORDENÓ {host.NameOf(arrest.OrderedBy).ToUpperInvariant()}";
                return true;
            }
            return false;
        }

        /// <summary>El menú de la coima, junto al otro (o al propio, si no se lo ve). True si lo dibujó.</summary>
        private bool DrawBribe()
        {
            BribeSide side = BribeMenu;
            ArrestView arrest = View;
            if (side == BribeSide.None || arrest == null) return false;
            byte otherId = side == BribeSide.Answer ? arrest.BribeFrom : arrest.DetainedBy;
            Vector3 anchor = player.transform.position + Vector3.up * 2.1f;
            foreach (NetClientHost.RemoteInfo other in host.Others)
            {
                if (other.Id == otherId) anchor = other.Position + Vector3.up * 1.7f;
            }
            Vector3 screen = view.WorldToScreenPoint(anchor);
            if (screen.z <= 0f) screen = new Vector3(Screen.width * 0.5f, Screen.height * 0.55f, 1f);
            HudKit.Begin();
            if (side == BribeSide.Answer)
            {
                Rect answer = ObjectMenu.Open(screen, $"Coima de {host.NameOf(otherId)}", 2);
                float y = ObjectMenu.FirstRow(answer);
                y = ObjectMenu.Row(answer, y, bribeCursor.Index == 0, $"Aceptar {HudKit.Money(arrest.BribeOffer)}", "lo soltás con todo; se suma al turno", true);
                ObjectMenu.Row(answer, y, bribeCursor.Index == 1, "Rechazar", $"sigue la entrega · {Mathf.CeilToInt(arrest.BribeOfferLeft)} s para contestar", true);
                return true;
            }
            int min = BribeRules.MinOffer(Tuning, arrest.BribeLast);
            int max = BribeRules.MaxOffer(Tuning, arrest.Balance);
            string blocked = OfferBlocked(arrest, min, max);
            int shown = Mathf.Clamp(offer < min ? min : offer, min, Mathf.Max(min, max));
            Rect rect = ObjectMenu.Open(screen, "Coima", 1, blocked == null ? 0 : 1);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, $"Ofrecer {HudKit.Money(arrest.BribeAmount > 0 ? arrest.BribeAmount : shown)}",
                blocked ?? $"← → o rueda: el monto · en tu cuenta: {HudKit.Money(arrest.Balance)}", blocked == null);
            return true;
        }

        /// <summary>Policía: hay un ladrón suelto a distancia de escuchar el "¡rendite!".</summary>
        public bool RobberInEarshot()
        {
            if (host == null || Tuning == null || roles.Role == null || !roles.Role.IsPolice) return false;
            Vector3 me = player.transform.position;
            foreach (NetClientHost.RemoteInfo other in host.Others)
            {
                if (!other.Robber || other.Police || other.Detained || other.Arrested) continue;
                Vector3 d = other.Position - me;
                d.y = 0f;
                if (d.magnitude <= Tuning.OrderRange) return true;
            }
            return false;
        }

        private void OnGUI()
        {
            if (ModalUi.Open) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            if (DrawBribe()) return;
            if (TargetId == 0) return;
            Vector3 screen = view.WorldToScreenPoint(targetHead);
            if (screen.z <= 0f) return;
            HudKit.Begin();
            bool info = TargetKind == ArrestKind.None;
            bool enabled = !info && targetInReach;
            ArrestView arrest = View;
            float progress = arrest != null && arrest.Doing == TargetKind && arrest.DoingTo == TargetId ? arrest.DoingProgress : -1f;
            Rect rect = ObjectMenu.Open(screen, targetName, 1, enabled ? 0 : 1);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, Label(TargetKind, info), targetDetail, enabled, progress);
        }
    }
}
