namespace Litoral.Simulation.Missions
{
    /// <summary>Lo que pide un paso de una misión guiada.</summary>
    public enum MissionGoal
    {
        /// <summary>Hablar con el dueño del Parador.</summary>
        TalkToOwner,
        /// <summary>Salir a la Ciudad por la ruta (llegar al Puente o entrar).</summary>
        GoToCity,
        /// <summary>Ponerse el pasamontañas (ser ladrón).</summary>
        PutOnMask,
        /// <summary>Pasar un objeto de un mueble a la mochila.</summary>
        TakeLoot,
        /// <summary>Venderle al reducidor.</summary>
        SellToFence,
        /// <summary>Juntar la plata de la mesa del reducidor.</summary>
        CollectCash,
        /// <summary>Volver al refugio (el Parador). Es el único que cuenta solo si se cumple ahora.</summary>
        ReturnToRefuge,
    }
}
