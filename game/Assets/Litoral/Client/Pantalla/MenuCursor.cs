using UnityEngine;

namespace Litoral.Client.Interface
{
    /// <summary>
    /// La opción elegida en un menú junto al objeto (GDD §17, sesión 18): la rueda del mouse la mueve y la E la usa,
    /// como en el género. Cada controlador tiene el suyo; al cambiar de objeto vuelve a la primera opción.
    /// </summary>
    public sealed class MenuCursor
    {
        /// <summary>La única tecla para usar lo que está al lado (las demás teclas son para cosas que no son junto a un objeto).</summary>
        public const KeyCode UseKey = KeyCode.E;

        private object target;

        public int Index { get; private set; }

        /// <summary>Rueda de este cuadro: hacia abajo baja en la lista.</summary>
        public static float Wheel => Input.mouseScrollDelta.y;

        /// <summary>
        /// Una vez por cuadro, con el objeto (cualquier valor que lo identifique) y cuántas opciones tiene.
        /// Con <paramref name="locked"/> (por ejemplo, mientras se mantiene la E) la rueda no cambia la opción.
        /// </summary>
        public int Update(object targetKey, int count, bool locked = false)
        {
            if (!Equals(targetKey, target))
            {
                target = targetKey;
                Index = 0;
            }
            if (count <= 0) return Index = 0;
            float wheel = locked ? 0f : Wheel;
            if (wheel < 0f) Index++;
            else if (wheel > 0f) Index--;
            return Index = Mathf.Clamp(Index, 0, count - 1);
        }

        /// <summary>Elige una opción a mano (las demos).</summary>
        public void Set(int index) => Index = Mathf.Max(0, index);

        public void Reset()
        {
            target = null;
            Index = 0;
        }
    }
}
