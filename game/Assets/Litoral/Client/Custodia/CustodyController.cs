using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Fame;
using Litoral.Client.Heists;
using Litoral.Client.Roles;
using Litoral.Simulation.Custody;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Litoral.Client.Custody
{
    /// <summary>
    /// H2.7: rendición (X mantenida, quieto), esposado, parte en blanco y negro y reaparición
    /// (<see cref="CustodySystem"/>). La policía avisa cuando lo esposa; acá se arma el parte con lo que se perdió.
    /// El derribo está en la simulación y se usa cuando lleguen las armas (H5).
    /// </summary>
    [DefaultExecutionOrder(9)]
    public sealed class CustodyController : MonoBehaviour
    {
        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private KeyboardMouseInput keyboard;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private FameController fame;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private CustodySettings settings;
        [SerializeField] private HandsUpPose playerHands;
        [Tooltip("El Parador (H3.2): ahí se reaparece, frente a las piezas")]
        [SerializeField] private Litoral.Client.Parador.ParadorController parador;

        private Volume grayVolume;

        public RobberCustody State { get; private set; }
        public CustodyTuning Tuning { get; private set; }

        /// <summary>La demo mantiene la tecla de rendirse.</summary>
        public bool DemoHoldSurrender { get; set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        private void Awake()
        {
            Tuning = settings.ToTuning();
            State = new RobberCustody(Tuning);
            // Blanco y negro para el parte: un volumen propio, con prioridad, que se enciende de a poco.
            grayVolume = new GameObject("BlancoYNegro").AddComponent<Volume>();
            grayVolume.isGlobal = true;
            grayVolume.priority = 100f;
            grayVolume.weight = 0f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-100f);
            color.contrast.Override(20f);
            grayVolume.profile = profile;
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void OnTick(float deltaTime)
        {
            bool robber = roles.Role != null && roles.Role.IsRobber;
            bool holding = DemoHoldSurrender || (keyboard.Active && Input.GetKey(KeyCode.X));
            if (State.Status == CustodyStatus.Free && !robber) holding = false;
            CustodySystem.Tick(State, Tuning, holding, player.State.HorizontalSpeed, deltaTime);
            foreach (CustodyEvent e in State.Events) OnEvent(e);

            keyboard.Frozen = State.Immobile;
            playerHands.Raised = State.Status == CustodyStatus.Surrendered || State.Status == CustodyStatus.Cuffed || State.Status == CustodyStatus.Detained;
        }

        private void Update()
        {
            if (State.CanChoose)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Choose(RespawnPlace.Base);
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.Return)) Choose(RespawnPlace.Parador);
            }
            float target = State.InReport ? 1f : 0f;
            grayVolume.weight = Mathf.MoveTowards(grayVolume.weight, target, Time.deltaTime / Mathf.Max(settings.GrayFadeSeconds, 0.01f));
        }

        public bool Choose(RespawnPlace place) => CustodySystem.Choose(State, Tuning, place);

        /// <summary>Mantiene X ahora (rendirse o bajar las manos): va en el comando de red.</summary>
        public bool HoldingSurrender => DemoHoldSurrender || (keyboard.Active && Input.GetKey(KeyCode.X));

        /// <summary>F3 parte C: en red, el estado que decide el servidor (rendido, esposado, liberado).</summary>
        public void Mirror(CustodyStatus status, float handoverLeft)
        {
            CustodySystem.Mirror(State, status, handoverLeft);
            foreach (CustodyEvent e in State.Events) OnEvent(e);
            State.Events.Clear();
        }

        /// <summary>
        /// F3 parte C: en red cayó preso (o, F3 parte E, lo barrió el rastrillaje). El servidor ya secuestró la mochila (y el
        /// equipo, si no se rindió), bajó la fama y manda el parte; acá se muestra.
        /// </summary>
        public void ShowNetReport(ArrestReport report)
        {
            if (State.InReport) return;
            if (!fame.Networked)
            {
                report.FameBefore = fame.State.Level;
                fame.Arrested();
                report.FameAfter = fame.State.Level;
            }
            CustodySystem.ShowReport(State, report); // F3 parte E: con la fama en el servidor, el parte ya la trae
            State.Events.Clear();
            Debug.Log($"[Litoral] Custodia: preso en red ({report.Reason}, lo arrestó {report.Officer}), perdió {report.LostValue}, equipo {(report.KeptEquipment ? "conservado" : "perdido")}");
        }

        /// <summary>
        /// La policía lo esposó: pierde lo de la mochila (y el golpe en curso, si había) y la fama; si no se había rendido,
        /// también el equipo (la mochila comprada).
        /// </summary>
        public void Arrested()
        {
            if (State.InReport) return;
            var report = new ArrestReport
            {
                LostCash = heist.Bag.Cash,
                LostItems = heist.Bag.Grid.CountExceptCash,
                FameBefore = fame.State.Level,
            };
            report.LostValue = heist.RobberArrested();
            Equipment(report, CustodySystem.KeepsEquipment(State));
            fame.Arrested();
            report.FameAfter = fame.State.Level;
            CustodySystem.Cuff(State, report);
            Debug.Log($"[Litoral] Custodia: esposado ({report.Reason}), perdió {report.LostValue}");
        }

        private void OnEvent(CustodyEvent e)
        {
            Debug.Log($"[Litoral] Custodia: {e} a los {Time.time:0.0} s");
            switch (e)
            {
                case CustodyEvent.Surrendered:
                    Say("¡MANOS ARRIBA!", "Te rendiste: no te pueden lastimar, pero si te alcanzan te esposan. Mantené X para bajarlas.", false);
                    break;
                case CustodyEvent.HandsDown:
                    Say("BAJASTE LAS MANOS", "Podés volver a correr.", true);
                    break;
                case CustodyEvent.Fell:
                    var report = new ArrestReport { LostCash = heist.Bag.Cash, LostItems = heist.Bag.Grid.CountExceptCash, FameBefore = fame.State.Level };
                    report.LostValue = heist.RobberArrested();
                    Equipment(report, false);
                    fame.Arrested();
                    report.FameAfter = fame.State.Level;
                    CustodySystem.Fall(State, report);
                    break;
                case CustodyEvent.Respawned:
                    Respawn();
                    break;
            }
        }

        /// <summary>El equipo al caer preso: rendido lo conserva; si no, vuelve a la mochila de arranque.</summary>
        private void Equipment(ArrestReport report, bool keep)
        {
            report.KeptEquipment = keep;
            if (heist.Bag.Upgraded)
            {
                report.BagWidth = heist.Bag.Grid.Width;
                report.BagHeight = heist.Bag.Grid.Height;
            }
            if (!keep) heist.Bag.LoseEquipment();
            Debug.Log($"[Litoral] Custodia: equipo {(keep ? "conservado" : "perdido")} (mochila {report.BagWidth}x{report.BagHeight})");
        }

        private void Respawn()
        {
            parador.MoveTo(parador.RespawnPosition, parador.RespawnYaw);
            Say("REAPARECISTE EN EL PARADOR", "Frente a las piezas, sin mochila y sin rol. Lo del escondite sigue ahí.", true);
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }
    }
}
