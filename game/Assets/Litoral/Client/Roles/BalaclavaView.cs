using UnityEngine;

namespace Litoral.Client.Roles
{
    /// <summary>Muestra u oculta el pasamontañas del personaje (y el pelo, que queda adentro).</summary>
    public sealed class BalaclavaView : MonoBehaviour
    {
        public const string MaskPart = "Pasamontanas";
        private const string HairPart = "Personaje_Pelo";

        private Renderer mask;
        private Renderer hair;

        public bool Available => Find() && mask != null;

        public void SetWorn(bool worn)
        {
            if (!Find() || mask == null) return;
            mask.enabled = worn;
            if (hair != null) hair.enabled = !worn;
        }

        private bool Find()
        {
            if (mask != null) return true;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name == MaskPart) mask = renderer;
                else if (renderer.name == HairPart) hair = renderer;
            }
            return mask != null;
        }
    }
}
