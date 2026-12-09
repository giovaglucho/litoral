namespace Litoral.Simulation.Heists
{
    /// <summary>Acciones con barra del menú de un golpe chico (cada una tiene su tiempo en los datos).</summary>
    public enum HeistAction
    {
        /// <summary>Panel de alarma: lento y silencioso; la alarma no suena.</summary>
        TamperPanel,
        /// <summary>Panel de alarma: rápido, pero un vecino escucha y avisa a la policía.</summary>
        SmashPanel,
        /// <summary>Puerta de servicio desde afuera: romper (hace ruido y dispara la alarma).</summary>
        ForceDoor,
        /// <summary>Puerta de servicio desde afuera: con ganzúa, silencioso (gasta una; mismo tiempo que romper).</summary>
        PickDoor,
        /// <summary>Puerta de servicio desde adentro.</summary>
        OpenDoor,
        /// <summary>Caja registradora: romperla (hace ruido y dispara la alarma).</summary>
        BreakRegister,
        /// <summary>Caja registradora: con ganzúa, silencioso (gasta una; mismo tiempo que romper).</summary>
        PickRegister,
        /// <summary>Vitrina: romper el vidrio (rápido, dispara la alarma). Como en el género, no tiene ganzúa.</summary>
        SmashCase,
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
