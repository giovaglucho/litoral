namespace Litoral.Simulation.Banking
{
    /// <summary>
    /// Cuenta del Banco Ribereño: plata limpia (GDD §10). Abre en cero y se carga solo lavando;
    /// en el banco no se deposita efectivo. Nadie la saca hasta el Operativo; no se pierde si al jugador lo arrestan.
    /// </summary>
    public sealed class BankAccount
    {
        public bool IsOpen { get; private set; }
        public int Balance { get; private set; }

        /// <summary>Abre la cuenta, en cero (el costo de apertura se paga aparte y se gasta).</summary>
        public void Open() => IsOpen = true;

        /// <summary>Suma plata ya lavada (escritorio de lavado o dueño del Parador). Sin cuenta no entra nada.</summary>
        public void AddLaundered(int amount)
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
