namespace Litoral.Simulation.Heists
{
    /// <summary>Acciones con barra del menú de un golpe chico (cada una tiene su tiempo en los datos).</summary>
    public enum HeistAction
    {
        /// <summary>Panel de alarma: lento y silencioso; la alarma no suena.</summary>
        TamperPanel,
        /// <summary>Panel de alarma: rápido, pero un vecino escucha y avisa a la policía.</summary>
        SmashPanel,
        /// <summary>Puerta de servicio desde afuera: rápido, dispara la alarma.</summary>
        ForceDoor,
        /// <summary>Puerta de servicio desde afuera: ganzúa, lento y silencioso.</summary>
        PickDoor,
        /// <summary>Puerta de servicio desde adentro.</summary>
        OpenDoor,
        OpenRegister,
        /// <summary>Vitrina: romper el vidrio (rápido, dispara la alarma).</summary>
        SmashCase,
        /// <summary>Vitrina: forzar la cerradura (lento y silencioso).</summary>
        PickCase,
        SearchCabinet,
        /// <summary>Caja fuerte: pide la llave que tiene el encargado.</summary>
        OpenSafeWithKey,
        /// <summary>Caja fuerte: pide un taladro (todavía no existe en el juego).</summary>
        DrillSafe,
        /// <summary>Al encargado con las manos arriba: que dé la llave.</summary>
        AskForKey,
        /// <summary>Mueble ya abierto con cosas adentro: abrir su grilla (instantáneo).</summary>
        Browse,
    }
}
