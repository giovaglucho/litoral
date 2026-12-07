namespace Litoral.Simulation.Banking
{
    public struct BankInput
    {
        /// <summary>Mantiene la tecla del trámite en la ventanilla (abrir la cuenta).</summary>
        public bool HoldOpen;
        /// <summary>Mantiene la tecla del cajero (extraer).</summary>
        public bool HoldWithdraw;
    }
}
