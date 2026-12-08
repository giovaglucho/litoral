namespace Litoral.Simulation.Police
{
    public enum PoliceEventKind
    {
        /// <summary>Un policía sale a la calle (el cliente lo pone donde dice su cuerpo).</summary>
        OnDuty,
        /// <summary>Un policía vuelve a la comisaría.</summary>
        OffDuty,
        /// <summary>Un policía va a un aviso.</summary>
        Responding,
        /// <summary>El primero en llegar al lugar del aviso.</summary>
        Arrived,
        /// <summary>Un policía vio al ladrón y sale a perseguirlo.</summary>
        Spotted,
        /// <summary>Ya nadie lo persigue: lo están buscando.</summary>
        LostSight,
        /// <summary>Dejaron de buscarlo.</summary>
        GaveUp,
        /// <summary>Lo esposaron.</summary>
        Arrested,
        /// <summary>Cerco: un policía sale a cortar el Paso.</summary>
        Blocking,
        /// <summary>Se terminó el cerco.</summary>
        BlockadeOver,
    }
}
