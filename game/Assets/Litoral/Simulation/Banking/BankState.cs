using System.Collections.Generic;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Banking
{
    /// <summary>Estado del banco para un jugador: su cuenta y lo que está haciendo en la ventanilla o el cajero.</summary>
    public sealed class BankState
    {
        public readonly BankAccount Account = new BankAccount();
        /// <summary>Está frente a la ventanilla.</summary>
        public bool NearCounter;
        /// <summary>Está frente al cajero.</summary>
        public bool NearAtm;
        /// <summary>El empleado preguntó "¿seguro?" y espera que vuelva a tocar la tecla.</summary>
        public bool AwaitingConfirm;
        /// <summary>Segundos que quedan para confirmar.</summary>
        public float ConfirmLeft;
        public HoldAction Withdrawing;
        /// <summary>Terminó una extracción: hasta soltar la tecla no empieza otra.</summary>
        public bool WaitRelease;
        /// <summary>Motivo del último <see cref="BankEvent.Refused"/>.</summary>
        public BankRefusal Refusal;
        /// <summary>Lo último que dio el cajero.</summary>
        public int LastWithdrawn;

        public readonly List<BankEvent> Events = new List<BankEvent>();
    }
}
