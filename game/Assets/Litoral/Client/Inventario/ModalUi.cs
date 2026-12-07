namespace Litoral.Client.Inventory
{
    /// <summary>
    /// Hay una ventana abierta (mochila, mueble o reducidor): el mouse queda suelto y el personaje no recibe teclado.
    /// La pantalla del barrio lo lee para no volver a capturar el mouse.
    /// </summary>
    public static class ModalUi
    {
        public static bool Open { get; set; }
    }
}
