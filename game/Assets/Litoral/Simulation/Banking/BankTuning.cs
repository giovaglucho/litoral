namespace Litoral.Simulation.Banking
{
    /// <summary>Números del Banco Ribereño (vienen de un asset de datos, no del código).</summary>
    public sealed class BankTuning
    {
        /// <summary>Distancia a la ventanilla o al cajero para usarlos (m).</summary>
        public float InteractDistance;
        /// <summary>Moverse más rápido que esto cancela el trámite o la extracción (m/s).</summary>
        public float CancelSpeed;
        /// <summary>Plata en efectivo que hay que depositar para abrir la cuenta (pasa a la cuenta).</summary>
        public int OpeningMinimum;
        /// <summary>Segundos que dura el trámite de abrir la cuenta.</summary>
        public float OpenSeconds;
        /// <summary>Cuánto entrega el cajero por extracción (o lo que quede, si hay menos).</summary>
        public int WithdrawAmount;
        /// <summary>Segundos que tarda el cajero en dar la plata.</summary>
        public float WithdrawSeconds;
    }
}
