namespace Litoral.Net
{
    /// <summary>Primer byte de cada mensaje.</summary>
    public enum MessageType : byte
    {
        /// <summary>Servidor → cliente (confiable): tu número de jugador y dónde aparecés.</summary>
        Welcome = 1,

        /// <summary>Servidor → cliente (secuenciado): cómo están todos los personajes en un tick.</summary>
        Snapshot = 2,

        /// <summary>Cliente → servidor (no confiable, redundante): los controles de los últimos ticks.</summary>
        Inputs = 3,
    }
}
