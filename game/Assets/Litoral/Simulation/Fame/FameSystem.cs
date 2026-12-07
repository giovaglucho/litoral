using System;

namespace Litoral.Simulation.Fame
{
    /// <summary>
    /// Fama del ladrón (GDD §5): 5 niveles. Sube mientras se sigue siendo ladrón en la Ciudad (y al escaparse de
    /// un golpe); mejora lo que paga el reducidor y la chance de botín extra, y apura a la policía.
    /// El que juega solo arranca en un nivel alto. Dejar de ser ladrón o caer arrestado la vuelve al arranque.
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

        /// <summary>Vuelve al nivel de arranque (dejó de ser ladrón o lo arrestaron).</summary>
        public static void Reset(FameState state, FameTuning tuning)
        {
            int start = Clamp(state.Solo ? tuning.SoloStartLevel : tuning.GroupStartLevel);
            bool changed = state.Level != start || state.Points != tuning.PointsForLevel[start - 1];
            state.Level = start;
            state.Points = tuning.PointsForLevel[start - 1];
            if (changed) state.Events.Add(FameEvent.Reset);
        }

        private static void AddPoints(FameState state, float points, FameTuning tuning)
        {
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

        public static float PriceFactor(FameState state, FameTuning tuning) => tuning.PriceFactor[state.Level - 1];
        public static float ExtraLootChance(FameState state, FameTuning tuning) => tuning.ExtraLootChance[state.Level - 1];
        public static float PoliceResponseFactor(FameState state, FameTuning tuning) => tuning.PoliceResponseFactor[state.Level - 1];

        private static int Clamp(int level) => Math.Min(Math.Max(level, 1), FameTuning.MaxLevel);
    }
}
