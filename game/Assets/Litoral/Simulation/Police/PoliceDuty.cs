using Litoral.Simulation.Inventory;

namespace Litoral.Simulation.Police
{
    /// <summary>El turno de policía de un jugador: si está de turno, sus cosas guardadas y lo que lleva ganado.</summary>
    public sealed class PoliceDuty
    {
        public bool OnDuty;

        /// <summary>La mochila propia, guardada en la comisaría durante el turno (se devuelve al terminar).</summary>
        public Backpack Personal;

        /// <summary>Lo ganado en este turno (se cobra al terminarlo, con tope).</summary>
        public int ShiftEarnings;

        /// <summary>Lo que quedó sin cobrar (no entraba en la mochila o se fue sin pasar por la mesa).</summary>
        public int PendingPay;

        /// <summary>F3 parte D: segundos que le quedan al bono del refuerzo (entró respondiendo el llamado).</summary>
        public float ReinforceLeft;

        public bool Reinforcing => OnDuty && ReinforceLeft > 0f;
    }
}
