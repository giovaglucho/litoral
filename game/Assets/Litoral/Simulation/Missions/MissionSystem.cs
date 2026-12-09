using System.Collections.Generic;

namespace Litoral.Simulation.Missions
{
    /// <summary>
    /// Avanza una misión guiada (GDD §5, "Vida nueva"). Los pasos van en orden; lo que el jugador hace antes de que le toque
    /// queda anotado y el paso se tilda cuando llega su turno (un paso por tick, para que se vea cada tilde).
    /// El último paso (volver al refugio) cuenta solo si se cumple en ese momento.
    /// </summary>
    public static class MissionSystem
    {
        /// <summary>"Vida nueva" sin el paso del auto (llega con los vehículos, H4).</summary>
        public static readonly MissionGoal[] NewLife =
        {
            MissionGoal.TalkToOwner,
            MissionGoal.GoToCity,
            MissionGoal.PutOnMask,
            MissionGoal.TakeLoot,
            MissionGoal.SellToFence,
            MissionGoal.CollectCash,
            MissionGoal.ReturnToRefuge,
        };

        public static void Tick(MissionState state, MissionFacts facts)
        {
            state.Events.Clear();
            if (!state.Active) return;
            foreach (MissionGoal goal in state.Goals)
            {
                if (goal != MissionGoal.ReturnToRefuge && facts.Met(goal)) state.seen.Add(goal);
            }
            MissionGoal current = state.Goals[state.Step];
            bool met = current == MissionGoal.ReturnToRefuge ? facts.AtRefuge : state.seen.Contains(current);
            if (!met) return;
            state.Step++;
            state.Events.Add(MissionEvent.StepCompleted);
            if (state.Step < state.Goals.Count) return;
            state.Completed = true;
            state.Events.Add(MissionEvent.Completed);
        }

        public static void Skip(MissionState state)
        {
            if (!state.Active) return;
            state.Skipped = true;
            state.Events.Add(MissionEvent.Skipped);
        }

        /// <summary>Vuelve al primer paso y olvida lo hecho.</summary>
        public static void Restart(MissionState state)
        {
            state.seen.Clear();
            state.Step = 0;
            state.Completed = false;
            state.Skipped = false;
            state.Events.Add(MissionEvent.Restarted);
        }

        public static MissionState NewLifeMission() => new MissionState(NewLife);
    }
}
