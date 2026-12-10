using System;

namespace Litoral.Simulation.Fame
{
    /// <summary>
    /// Fama del ladrón (GDD §5): 5 niveles. Sube por los delitos de la visita (F3 parte E: abrir muebles y cajas fuertes,
    /// escaparse de un golpe, cortarle el arresto a otro); mejora lo que paga el reducidor y la chance de botín extra.
    /// No endurece a la policía. El que juega solo arranca en un nivel alto. Salir de la Ciudad o caer la vuelve al arranque.
    /// </summary>
    public static class FameSystem
    {
        public static void Tick(FameState state, bool robberInCity, FameTuning tuning, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            state.Events.Clear();
            if (!robberInCity) return;
            AddPoints(state, tuning.PointsPerSecond * deltaTime, tuning);
        }

        /// <summary>Se escapó de un golpe con algo encima.</summary>
        public static void Escaped(FameState state, FameTuning tuning)
        {
            state.Events.Add(FameEvent.EscapeBonus);
            AddPoints(state, tuning.EscapeBonus, tuning);
        }

        /// <summary>F3 parte E: un delito que suma fama (los puntos vienen de los datos).</summary>
        public static void Crime(FameState state, float points, FameTuning tuning)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (points <= 0f) return;
            AddPoints(state, points, tuning);
        }

        /// <summary>
        /// F3 parte E: se pone el pasamontañas con <paramref name="groupSize"/> compañeros contando a él: si todavía no sumó nada
        /// desde el último arranque, arranca con el nivel de ese grupo. Si ya sumó, la fama que tiene se queda.
        /// </summary>
        public static void Start(FameState state, int groupSize, FameTuning tuning)
        {
            if (!state.Fresh) return;
            state.GroupSize = groupSize < 1 ? 1 : groupSize;
            Reset(state, tuning);
        }

        /// <summary>Vuelve al nivel de arranque (dejó de ser ladrón o lo arrestaron).</summary>
        public static void Reset(FameState state, FameTuning tuning)
        {
            state.Fresh = true;
            int start = Clamp(StartLevel(state.GroupSize, tuning));
            bool changed = state.Level != start || state.Points != tuning.PointsForLevel[start - 1];
            state.Level = start;
            state.Points = tuning.PointsForLevel[start - 1];
            if (changed) state.Events.Add(FameEvent.Reset);
        }

        private static void AddPoints(FameState state, float points, FameTuning tuning)
        {
            if (points > 0f) state.Fresh = false;
            state.Points += points;
            while (state.Level < FameTuning.MaxLevel && state.Points >= tuning.PointsForLevel[state.Level])
            {
                state.Level++;
                state.Events.Add(FameEvent.LevelUp);
            }
        }

        /// <summary>Avance hacia el próximo nivel (0 a 1; 1 en el máximo).</summary>
        public static float Progress(FameState state, FameTuning tuning)
        {
            if (state.Level >= FameTuning.MaxLevel) return 1f;
            float from = tuning.PointsForLevel[state.Level - 1];
            float to = tuning.PointsForLevel[state.Level];
            return to <= from ? 1f : Math.Clamp((state.Points - from) / (to - from), 0f, 1f);
        }

        /// <summary>Nivel de arranque según cuántos juegan juntos; una pareja sin dato arranca como grupo.</summary>
        public static int StartLevel(int groupSize, FameTuning tuning)
        {
            if (groupSize <= 1) return tuning.SoloStartLevel;
            if (groupSize == 2 && tuning.PairStartLevel > 0) return tuning.PairStartLevel;
            return tuning.GroupStartLevel;
        }

        /// <summary>Lo que paga de más el contrabandista por la carga (1 si los datos no lo traen).</summary>
        public static float CargoPriceFactor(FameState state, FameTuning tuning) =>
            tuning.CargoPriceFactor != null && tuning.CargoPriceFactor.Length >= state.Level ? tuning.CargoPriceFactor[state.Level - 1] : 1f;

        public static float PriceFactor(FameState state, FameTuning tuning) => tuning.PriceFactor[state.Level - 1];
        public static float ExtraLootChance(FameState state, FameTuning tuning) => tuning.ExtraLootChance[state.Level - 1];

        private static int Clamp(int level) => Math.Min(Math.Max(level, 1), FameTuning.MaxLevel);
    }
}
