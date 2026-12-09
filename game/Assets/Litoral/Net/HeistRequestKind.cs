namespace Litoral.Net
{
    /// <summary>Qué pide el cliente sobre los objetos (F2 parte C).</summary>
    public enum HeistRequestKind : byte
    {
        /// <summary>Mover un objeto a una celda.</summary>
        Move = 1,

        /// <summary>Mandarlo al primer lugar libre de la otra grilla (doble clic o "Tomar todo").</summary>
        QuickMove = 2,

        /// <summary>Cerrar la ventana del mueble.</summary>
        CloseContainer = 3,
    }
}
