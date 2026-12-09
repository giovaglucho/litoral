namespace Litoral.Net
{
    /// <summary>Constantes de la red (F1, ADR 0005): puerto, clave de conexión y cuánto se repite cada control.</summary>
    public static class NetProtocol
    {
        public const int DefaultPort = 7777;

        /// <summary>Clave que manda el cliente al conectarse: si no coincide, el servidor no lo atiende.</summary>
        public const string ConnectionKey = "litoral-f1";

        /// <summary>Cada paquete de controles repite los últimos tantos ticks: si se pierde uno, el siguiente lo trae.</summary>
        public const int InputRedundancy = 6;

        /// <summary>Ticks por segundo de la simulación (igual que <c>SimulationRunner</c>).</summary>
        public const int TicksPerSecond = 30;

        /// <summary>Tope de controles que el servidor procesa por jugador en un segundo (por si un cliente manda de más).</summary>
        public const int MaxInputsPerSecond = 40;
    }
}
