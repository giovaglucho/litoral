namespace Litoral.Simulation.Trash
{
    /// <summary>Qué es lo que sale de un contenedor.</summary>
    public enum TrashLootKind
    {
        /// <summary>Un objeto que va a la grilla (y se vende al reducidor).</summary>
        Item,
        /// <summary>Efectivo: al revelarse pasa directo a la plata encima.</summary>
        Cash,
        /// <summary>Un paquete: clic derecho → Abrir y se convierte en otro objeto.</summary>
        Package,
    }
}
