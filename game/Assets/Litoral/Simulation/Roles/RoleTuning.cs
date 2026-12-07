namespace Litoral.Simulation.Roles
{
    /// <summary>Números de diseño de los roles (vienen de un asset; acá no hay valores fijos).</summary>
    public sealed class RoleTuning
    {
        /// <summary>Segundos manteniendo la tecla para ponerse el pasamontañas.</summary>
        public float MaskOnSeconds;

        /// <summary>Segundos manteniendo la tecla para sacárselo.</summary>
        public float MaskOffSeconds;

        /// <summary>m/s: moverse más rápido que esto cancela la acción.</summary>
        public float CancelSpeed;
    }
}
