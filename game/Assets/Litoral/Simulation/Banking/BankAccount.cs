namespace Litoral.Simulation.Banking
{
    /// <summary>
    /// Cuenta del Banco Ribereño: plata limpia (GDD §10). Nadie la saca hasta el Operativo;
    /// no se pierde si al jugador lo arrestan.
    /// </summary>
    public sealed class BankAccount
    {
        public bool IsOpen { get; private set; }
        public int Balance { get; private set; }

        /// <summary>Abre la cuenta con un primer depósito.</summary>
        public void Open(int firstDeposit)
        {
            IsOpen = true;
            Deposit(firstDeposit);
        }

        /// <summary>Suma plata limpia (lavado, H3.2). Sin cuenta no entra nada.</summary>
        public void Deposit(int amount)
        {
            if (IsOpen && amount > 0) Balance += amount;
        }

        /// <summary>Saca hasta <paramref name="amount"/>; devuelve cuánto salió.</summary>
        public int Withdraw(int amount)
        {
            if (!IsOpen || amount <= 0) return 0;
            int taken = amount < Balance ? amount : Balance;
            Balance -= taken;
            return taken;
        }
    }
}
