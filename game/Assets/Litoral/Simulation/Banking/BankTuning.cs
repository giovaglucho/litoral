namespace Litoral.Simulation.Banking
{
    /// <summary>Números del Banco Ribereño (vienen de un asset de datos, no del código).</summary>
    public sealed class BankTuning
    {
        /// <summary>Distancia a la ventanilla o al cajero para usarlos (m).</summary>
        public float InteractDistance;
        /// <summary>Moverse más rápido que esto cancela la extracción (m/s).</summary>
        public float CancelSpeed;
        /// <summary>Costo de abrir la cuenta, en efectivo. Se gasta: no pasa a la cuenta.</summary>
        public int OpeningCost;
        /// <summary>Segundos que el empleado espera la confirmación.</summary>
        public float ConfirmSeconds;
        /// <summary>Cuánto entrega el cajero por extracción (o lo que quede, si hay menos).</summary>
        public int WithdrawAmount;
        /// <summary>Segundos que tarda el cajero en dar la plata.</summary>
        public float WithdrawSeconds;
    }
}
