namespace Litoral.Simulation.Heists
{
    /// <summary>Por qué una acción del menú no se puede hacer (la pantalla lo explica).</summary>
    public enum BlockReason
    {
        None,
        /// <summary>Hay que ser ladrón (ponerse el pasamontañas en la Ciudad).</summary>
        NotRobber,
        /// <summary>La caja fuerte pide su llave.</summary>
        NeedsKey,
        /// <summary>Hace falta una herramienta que todavía no se tiene.</summary>
        NeedsTool,
        /// <summary>Primero hay que apuntarle a la persona.</summary>
        NotControlled,
        /// <summary>No hay ganzúas en la mochila (se compran en el mercado negro).</summary>
        NeedsLockpick,
    }
}
