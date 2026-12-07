namespace Litoral.Simulation.Roles
{
    /// <summary>Rol del jugador (GDD §4). Solo existe dentro de la Ciudad; en el Cordón no hay roles.</summary>
    public enum CityRole
    {
        /// <summary>Fuera de la Ciudad (el Cordón): no hay roles.</summary>
        None,

        /// <summary>Entró a cara descubierta: recorre, marca objetivos, compra; no roba ni usa armas.</summary>
        Neighbor,

        /// <summary>Se puso el pasamontañas en la Ciudad: deja de serlo solo saliendo de la Ciudad.</summary>
        Robber,
    }
}
