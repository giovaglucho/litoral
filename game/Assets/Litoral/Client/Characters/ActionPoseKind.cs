namespace Litoral.Client.Characters
{
    /// <summary>Poses genéricas durante una acción larga (MB.3). El número es el valor del parámetro "Accion" del Animator.</summary>
    public enum ActionPoseKind
    {
        None = 0,
        /// <summary>En cuclillas: forzar una puerta, abrir la caja fuerte.</summary>
        Squat = 1,
        /// <summary>Rodilla en el piso con las manos adelante: el panel de alarma.</summary>
        Kneel = 2,
        /// <summary>Un golpe: romper una vitrina o el panel.</summary>
        Strike = 3,
        /// <summary>Parado con las manos adelante: la caja, un mueble, ponerse la máscara, esposar.</summary>
        Handle = 4,
    }
}
