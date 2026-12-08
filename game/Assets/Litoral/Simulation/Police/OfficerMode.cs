namespace Litoral.Simulation.Police
{
    public enum OfficerMode
    {
        /// <summary>En la comisaría, fuera de la calle.</summary>
        Off,
        /// <summary>Recorre las calles caminando.</summary>
        Patrol,
        /// <summary>Va corriendo a un aviso (golpe denunciado o pedido de refuerzo).</summary>
        Respond,
        /// <summary>Ve (o acaba de ver) al ladrón y lo persigue.</summary>
        Chase,
        /// <summary>Lo perdió de vista: lo busca donde lo vio por última vez.</summary>
        Search,
        /// <summary>Vuelve a la comisaría (sobraba gente en la calle).</summary>
        Return,
        /// <summary>Cerco (GDD 3.0): corta el Paso un rato y mira hacia la Ciudad; si ve al ladrón, lo persigue.</summary>
        Block,
    }
}
