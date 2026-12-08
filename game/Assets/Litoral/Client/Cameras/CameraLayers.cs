using UnityEngine;

namespace Litoral.Client.Cameras
{
    /// <summary>
    /// Capas que la cámara atraviesa (MB.2): "Detalle" (barandas, rejas, faroles, bancos de plaza, plantas) y
    /// "Personajes" (los cuerpos de la gente y la policía). Siguen chocando con el personaje; solo la cámara no las ve.
    /// </summary>
    public static class CameraLayers
    {
        public const string Detail = "Detalle";
        public const string Characters = "Personajes";

        /// <summary>Lo que sí frena a la cámara: paredes, techos, pisos, autos y muebles grandes.</summary>
        public static int Blocking
        {
            get
            {
                int ignored = Physics.IgnoreRaycastLayer | 1 << 1; // TransparentFX
                int detail = LayerMask.NameToLayer(Detail);
                int characters = LayerMask.NameToLayer(Characters);
                if (detail >= 0) ignored |= 1 << detail;
                if (characters >= 0) ignored |= 1 << characters;
                return ~ignored;
            }
        }
    }
}
