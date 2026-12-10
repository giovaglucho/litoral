using Litoral.Client.Barrio;
using Litoral.Client.Roles;
using Litoral.Simulation.Fame;
using UnityEngine;

namespace Litoral.Client.Fame
{
    /// <summary>
    /// H2.5: la fama del jugador. Corre <see cref="FameSystem"/> en cada tick (sube siendo ladrón en la Ciudad),
    /// la vuelve al arranque al dejar de ser ladrón o al caer arrestado, y ofrece sus efectos al golpe y al reducidor.
    /// Sin red se juega solo (arranca alto, GDD §5). En red (F3 parte E) la lleva el servidor por delitos y acá se copia.
    /// Con "-fama-puntos N" (demo grabada) arranca con esos puntos.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class FameController : MonoBehaviour
    {
        [SerializeField] private SimulationRunner runner;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private FameSettings settings;

        private FameTuning tuning;
        private bool wasRobber;
        private int seenLevelUps = -1;

        /// <summary>F3 parte E: en red la fama la lleva el servidor (null sin red o si el servidor no la lleva).</summary>
        private Litoral.Net.CrewView Server =>
            Litoral.Client.Red.NetClientHost.Instance != null && Litoral.Client.Red.NetClientHost.Instance.Joined ? Litoral.Client.Red.NetClientHost.Instance.Crew : null;

        /// <summary>F3 parte E: la fama viene del servidor (la ventana solo la muestra).</summary>
        public bool Networked => Server != null;

        public FameState State { get; private set; }
        public FameTuning Tuning => tuning;

        /// <summary>F3 parte E: números de los grupos y de la visita (los usa el servidor).</summary>
        public Litoral.Simulation.Groups.CrewTuning CrewTuning => settings.ToCrewTuning();
        public bool RobberInCity => roles.Role != null && roles.Role.IsRobber && monitor.InCity;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        public float PriceFactor => FameSystem.PriceFactor(State, tuning);
        public float ExtraLootChance => FameSystem.ExtraLootChance(State, tuning);
        public float Progress => FameSystem.Progress(State, tuning);

        private void Awake()
        {
            tuning = settings.ToTuning();
            State = new FameState(tuning, solo: true);
            if (float.TryParse(CommandLine.Get("-fama-puntos"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float points))
            {
                State.Points = points;
                State.Level = 1;
                while (State.Level < FameTuning.MaxLevel && State.Points >= tuning.PointsForLevel[State.Level]) State.Level++;
            }
        }

        private void OnEnable() => runner.Ticked += OnTick;
        private void OnDisable() => runner.Ticked -= OnTick;

        private void OnTick(float deltaTime)
        {
            Litoral.Net.CrewView server = Server;
            if (server != null)
            {
                Mirror(server);
                return;
            }
            bool robber = RobberInCity;
            // Dejó de ser ladrón (salió de la Ciudad): la fama vuelve al arranque, sin aviso (ya avisa el rol).
            if (wasRobber && !robber) FameSystem.Reset(State, tuning);
            wasRobber = robber;
            FameSystem.Tick(State, robber, tuning, deltaTime);
            foreach (FameEvent e in State.Events)
            {
                if (e == FameEvent.LevelUp) SayLevel();
            }
        }

        /// <summary>F3 parte E: copia lo que dice el servidor; si subió de nivel, lo avisa.</summary>
        private void Mirror(Litoral.Net.CrewView server)
        {
            int level = Mathf.Clamp(server.FameLevel, 1, FameTuning.MaxLevel);
            bool up = seenLevelUps >= 0 && server.LevelUps != seenLevelUps && level > State.Level;
            seenLevelUps = server.LevelUps;
            State.GroupSize = Mathf.Max(1, server.FameGroupSize);
            State.Level = level;
            float from = tuning.PointsForLevel[level - 1];
            float to = level < FameTuning.MaxLevel ? tuning.PointsForLevel[level] : from;
            State.Points = from + (to - from) * server.FameProgress;
            State.Events.Clear();
            if (up) SayLevel();
        }

        /// <summary>Se escapó de un golpe con algo encima: puntos extra.</summary>
        public void Escaped()
        {
            if (Networked) return; // en red los suma el servidor
            int before = State.Level;
            FameSystem.Escaped(State, tuning);
            if (State.Level > before) SayLevel();
        }

        /// <summary>Lo arrestaron: la fama vuelve al arranque.</summary>
        public void Arrested()
        {
            if (!Networked) FameSystem.Reset(State, tuning);
        }

        /// <summary>Bono de venta al reducidor del nivel actual, en % (35 = +35 %).</summary>
        public int SaleBonusPercent => Mathf.RoundToInt((PriceFactor - 1f) * 100f);
        /// <summary>Chance de botín extra del nivel actual, en %.</summary>
        public int ExtraLootPercent => Mathf.RoundToInt(ExtraLootChance * 100f);

        /// <summary>Qué da el nivel actual, en una línea.</summary>
        public string Bonuses()
        {
            int price = Mathf.RoundToInt((PriceFactor - 1f) * 100f);
            int extra = Mathf.RoundToInt(ExtraLootChance * 100f);
            string text = price > 0 ? $"reducidor +{price} %" : "reducidor sin extra";
            text += extra > 0 ? $" · {extra} % de botín extra" : " · sin botín extra";
            return text;
        }

        private void SayLevel()
        {
            MessageTitle = $"FAMA {State.Level}";
            MessageText = "Ahora: " + Bonuses() + ".";
            MessageTime = Time.time;
        }
    }
}
