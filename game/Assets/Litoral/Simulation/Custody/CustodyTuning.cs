namespace Litoral.Simulation.Custody
{
    /// <summary>Números de diseño de la rendición, el derribo y la reaparición (vienen de un asset).</summary>
    public sealed class CustodyTuning
    {
        /// <summary>Vida llena.</summary>
        public float MaxHealth;

        /// <summary>Segundos manteniendo la tecla (quieto) para levantar las manos.</summary>
        public float SurrenderSeconds;

        /// <summary>Segundos manteniendo la tecla para bajar las manos y volver a moverse.</summary>
        public float HandsDownSeconds;

        /// <summary>m/s: moverse más rápido que esto cancela la rendición a medio hacer.</summary>
        public float CancelSpeed;

        /// <summary>Segundos en el piso antes de caer si nadie lo levanta ni lo esposa.</summary>
        public float DownedSeconds;

        /// <summary>Segundos manteniendo la tecla en el piso para rendirse.</summary>
        public float SurrenderFromDownSeconds;

        /// <summary>Vida con la que se levanta un derribado.</summary>
        public float ReviveHealth;

        /// <summary>Segundos mínimos que se ve el parte antes de poder elegir.</summary>
        public float ReportSeconds;

        /// <summary>Cuenta regresiva para reaparecer, una vez elegido el lugar.</summary>
        public float RespawnSeconds;

        /// <summary>Si nadie elige, a los cuántos segundos se elige solo el Parador.</summary>
        public float AutoChooseSeconds;
    }
}
