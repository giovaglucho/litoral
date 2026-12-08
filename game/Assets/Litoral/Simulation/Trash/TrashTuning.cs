using System.Collections.Generic;

namespace Litoral.Simulation.Trash
{
    /// <summary>Números de los contenedores de basura (salen del asset Data/Basura).</summary>
    public sealed class TrashTuning
    {
        /// <summary>m para tocar E junto al contenedor.</summary>
        public float InteractDistance = 2.2f;
        /// <summary>m: más lejos que esto, el contenedor se cierra solo.</summary>
        public float CloseDistance = 3f;
        /// <summary>s que tarda en revelarse cada lugar (uno tras otro).</summary>
        public float RevealSeconds = 1.1f;
        /// <summary>s desde que se revisa hasta que se vuelve a llenar.</summary>
        public float RefillSeconds = 600f;
        public int MinItems = 1;
        public int MaxItems = 3;
        public int GridWidth = 5;
        public int GridHeight = 3;
        public readonly List<TrashLoot> Loot = new List<TrashLoot>();
        /// <summary>En qué se puede convertir un paquete al abrirlo.</summary>
        public readonly List<TrashLoot> PackageContents = new List<TrashLoot>();
    }
}
