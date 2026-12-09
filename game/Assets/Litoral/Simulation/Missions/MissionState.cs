using System.Collections.Generic;

namespace Litoral.Simulation.Missions
{
    /// <summary>Una misión guiada en curso: sus pasos, por cuál va y qué se hizo ya.</summary>
    public sealed class MissionState
    {
        internal readonly HashSet<MissionGoal> seen = new HashSet<MissionGoal>();

        public MissionState(IReadOnlyList<MissionGoal> goals)
        {
            Goals = goals;
        }

        public IReadOnlyList<MissionGoal> Goals { get; }

        /// <summary>Índice del paso actual (igual a la cantidad de pasos cuando se completó).</summary>
        public int Step { get; internal set; }

        public bool Completed { get; internal set; }
        public bool Skipped { get; internal set; }

        /// <summary>Se está jugando: ni completada ni salteada.</summary>
        public bool Active => !Completed && !Skipped;

        /// <summary>El paso actual, si la misión sigue.</summary>
        public MissionGoal? Current => Active && Step < Goals.Count ? Goals[Step] : (MissionGoal?)null;

        public bool Done(int index) => Completed || index < Step;

        public List<MissionEvent> Events { get; } = new List<MissionEvent>();
    }
}
