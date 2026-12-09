namespace Litoral.Client.Inventory
{
    /// <summary>
    /// Hay una ventana abierta (mochila, mueble, reducidor, menú de Esc o mapa grande): el mouse queda suelto y el
    /// personaje no recibe teclado. La pantalla del barrio lo lee para no volver a capturar el mouse.
    /// El juego no se pausa: es online.
    /// </summary>
    public static class ModalUi
    {
        private static bool windows;

        /// <summary>Hay algo abierto que suelta el mouse (cualquiera de las ventanas).</summary>
        public static bool Open
        {
            get => windows || Menu || Overlay || Panel;
            set => windows = value;
        }

        /// <summary>Mochila, mueble o reducidor (lo maneja la pantalla de inventario).</summary>
        public static bool Windows => windows;

        /// <summary>El menú de Esc (Seguir / Opciones / Salir).</summary>
        public static bool Menu { get; set; }

        /// <summary>Una ventana del Parador (escondite, charla, mercado, ruleta) o la carga de un viaje.</summary>
        public static bool Panel { get; set; }

        /// <summary>Una pantalla grande que tapa el juego: el mapa (M) o el códex (K).</summary>
        public static bool Overlay { get; set; }
    }
}
