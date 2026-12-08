using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>Un policía IA: su cuerpo (se mueve con las mismas reglas que un jugador) y lo que está haciendo.</summary>
    public sealed class PoliceOfficer
    {
        public readonly CharacterState Body = new CharacterState { Grounded = true };
        public OfficerMode Mode = OfficerMode.Off;
        /// <summary>Adónde va (aviso, último lugar donde vio al ladrón, próxima esquina de la patrulla).</summary>
        public Vec3 Goal;
        public Vec3 LastSeen;
        public bool SeesRobber;
        public float NoticeProgress;
        public float LostTimer;
        public float SearchTimer;
        /// <summary>Esquina de la que viene y a la que va mientras patrulla.</summary>
        public int PreviousNode = -1;
        public int NextNode = -1;
        /// <summary>Salió de la comisaría por un aviso: cuando termina, vuelve.</summary>
        public bool Extra;
        public bool ReachedSearchPoint;
        /// <summary>Es el del cerco: si deja de perseguir y el cerco sigue, vuelve a cortar el Paso.</summary>
        public bool Blockade;

        // Camino por las calles
        internal readonly List<int> Path = new List<int>();
        internal int PathIndex;
        internal Vec3 PathGoal;
        internal float StuckTimer;
        internal Vec3 StuckAnchor;
        internal float SidestepTimer;
        internal float SidestepSide = 1f;
        internal float ForcePathTimer;

        public bool OnDuty => Mode != OfficerMode.Off;
    }
}
