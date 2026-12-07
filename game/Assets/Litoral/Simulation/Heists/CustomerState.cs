namespace Litoral.Simulation.Heists
{
    public enum CustomerState
    {
        /// <summary>Comprando, tranquilo.</summary>
        Browsing,
        /// <summary>Al piso, con las manos arriba.</summary>
        Down,
        /// <summary>Corriendo hacia la calle para avisar.</summary>
        Fleeing,
        /// <summary>Se fue y avisó a la policía.</summary>
        Gone,
    }
}
