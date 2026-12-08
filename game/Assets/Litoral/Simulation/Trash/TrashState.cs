using System.Collections.Generic;

namespace Litoral.Simulation.Trash
{
    public sealed class TrashState
    {
        public TrashState(int seed)
        {
            Random = new System.Random(seed);
        }

        public readonly List<TrashBin> Bins = new List<TrashBin>();
        public readonly System.Random Random;
        public readonly List<TrashEvent> Events = new List<TrashEvent>();

        /// <summary>Segundos desde que arrancó.</summary>
        public double Time;

        /// <summary>El contenedor abierto (-1 ninguno).</summary>
        public int Open = -1;

        /// <summary>El contenedor más cercano al alcance de la mano (-1 ninguno).</summary>
        public int Near = -1;

        /// <summary>Tiempo que lleva revisando el lugar actual.</summary>
        public float RevealTimer;

        /// <summary>El último efectivo encontrado.</summary>
        public int LastCash;

        /// <summary>Lo que salió del último paquete abierto.</summary>
        public string LastPackage;

        public TrashBin OpenBin => Open >= 0 ? Bins[Open] : null;
    }
}
