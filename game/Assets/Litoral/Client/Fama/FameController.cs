using Litoral.Client.Barrio;
using Litoral.Client.Roles;
using Litoral.Simulation.Fame;
using UnityEngine;

namespace Litoral.Client.Fame
{
    /// <summary>
    /// H2.5: la fama del jugador. Corre <see cref="FameSystem"/> en cada tick (sube siendo ladrón en la Ciudad),
    /// la vuelve al arranque al dejar de ser ladrón o al caer arrestado, y ofrece sus efectos al golpe y al reducidor.
    /// Por ahora no hay grupos: se juega solo (arranca alto, GDD §5).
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

        public FameState State { get; private set; }
        public FameTuning Tuning => tuning;
        public bool RobberInCity => roles.Role != null && roles.Role.IsRobber && monitor.InCity;

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        public float PriceFactor => FameSystem.PriceFactor(State, tuning);
        public float ExtraLootChance => FameSystem.ExtraLootChance(State, tuning);
        public float PoliceResponseFactor => FameSystem.PoliceResponseFactor(State, tuning);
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

        /// <summary>Se escapó de un golpe con algo encima: puntos extra.</summary>
        public void Escaped()
        {
            int before = State.Level;
            FameSystem.Escaped(State, tuning);
            if (State.Level > before) SayLevel();
        }

        /// <summary>Lo arrestaron: la fama vuelve al arranque.</summary>
        public void Arrested() => FameSystem.Reset(State, tuning);

        /// <summary>Bono de venta al reducidor del nivel actual, en % (35 = +35 %).</summary>
        public int SaleBonusPercent => Mathf.RoundToInt((PriceFactor - 1f) * 100f);
        /// <summary>Chance de botín extra del nivel actual, en %.</summary>
        public int ExtraLootPercent => Mathf.RoundToInt(ExtraLootChance * 100f);

        /// <summary>Qué da el nivel actual, en una línea.</summary>
        public string Bonuses()
        {
            int price = Mathf.RoundToInt((PriceFactor - 1f) * 100f);
            int extra = Mathf.RoundToInt(ExtraLootChance * 100f);
            int police = Mathf.RoundToInt((1f - PoliceResponseFactor) * 100f);
            string text = price > 0 ? $"reducidor +{price} %" : "reducidor sin extra";
            text += extra > 0 ? $" · {extra} % de botín extra" : " · sin botín extra";
            if (police > 0) text += $" · policía {police} % más rápida";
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
