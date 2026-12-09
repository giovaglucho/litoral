namespace Litoral.Simulation.Parador
{
    /// <summary>Lo que se vende en el mercado negro del Parador (pestaña Equipo, sección Básico).</summary>
    public enum MarketItem
    {
        /// <summary>Mochila mediana: reemplaza la de arranque (es equipo: se conserva al rendirse).</summary>
        MediumBag,
        /// <summary>Bolso grande: reemplaza la mochila (es equipo).</summary>
        BigBag,
        /// <summary>Ganzúa: objeto de la mochila, de un solo uso (abre una puerta o una caja sin romper).</summary>
        Lockpick,
    }
}
