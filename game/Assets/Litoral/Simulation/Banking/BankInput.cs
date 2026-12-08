namespace Litoral.Simulation.Banking
{
    public struct BankInput
    {
        /// <summary>Tocó la tecla de la ventanilla en este tick (una vez pide la cuenta, otra vez confirma).</summary>
        public bool PressCounter;
        /// <summary>Mantiene la tecla del cajero (extraer).</summary>
        public bool HoldWithdraw;
    }
}
