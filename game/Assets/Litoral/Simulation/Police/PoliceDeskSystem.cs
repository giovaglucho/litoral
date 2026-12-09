using System;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Roles;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte B: la mesa de entradas de la comisaría (GDD §4, B10). Un vecino se anota si hay cupo: deja su mochila
    /// guardada y sale con el bolso de la fuerza. Al terminar el turno devuelve el bolso, recupera lo suyo y cobra lo
    /// ganado (con tope) en efectivo, si le entra en la mochila; lo que no entra queda para cobrar después.
    /// No se puede empezar otro turno sin cobrar el anterior. Si se va de la Ciudad de turno, el turno termina igual
    /// y lo ganado queda para cobrar en la mesa.
    /// </summary>
    public static class PoliceDeskSystem
    {
        /// <summary>Si se puede anotar ahora (el cupo se revisa antes de darle el equipo).</summary>
        public static PoliceRefusal CanSignUp(PlayerRole role, PoliceDuty duty, int onDuty, bool atDesk, PoliceTuning tuning)
        {
            if (!atDesk) return PoliceRefusal.TooFar;
            if (role == null || role.Role != CityRole.Neighbor || role.MaskOn) return PoliceRefusal.NotNeighbor;
            if (duty.PendingPay > 0) return PoliceRefusal.Unpaid;
            if (onDuty >= tuning.Slots) return PoliceRefusal.Full;
            return PoliceRefusal.None;
        }

        /// <summary>Se anota: guarda la mochila y le da el bolso de la fuerza.</summary>
        public static PoliceRefusal SignUp(PlayerRole role, PoliceDuty duty, ref Backpack bag, int onDuty, bool atDesk,
            PoliceTuning tuning)
        {
            PoliceRefusal refusal = CanSignUp(role, duty, onDuty, atDesk, tuning);
            if (refusal != PoliceRefusal.None) return refusal;
            role.BecomePolice();
            duty.OnDuty = true;
            duty.ShiftEarnings = 0;
            duty.Personal = bag;
            bag = new Backpack(tuning.BagWidth, tuning.BagHeight);
            return PoliceRefusal.None;
        }

        /// <summary>
        /// F3 parte D: responde el llamado de refuerzo desde donde esté (sin ir a la mesa), con las mismas condiciones del
        /// cupo y el bono del refuerzo por un rato.
        /// </summary>
        public static PoliceRefusal Reinforce(PlayerRole role, PoliceDuty duty, ref Backpack bag, int onDuty, bool callOpen,
            PoliceTuning tuning)
        {
            if (!callOpen) return PoliceRefusal.NoCall;
            PoliceRefusal refusal = SignUp(role, duty, ref bag, onDuty, true, tuning);
            if (refusal == PoliceRefusal.None) duty.ReinforceLeft = tuning.ReinforceMinutes * 60f;
            return refusal;
        }

        /// <summary>Si la Ciudad pide refuerzos: pocos policías de turno y una alarma reciente.</summary>
        public static bool CallOpen(int onDuty, int recentAlarms, PoliceTuning tuning) =>
            recentAlarms > 0 && onDuty < tuning.ReinforceBelow && onDuty < tuning.Slots;

        /// <summary>Termina el turno en la mesa: devuelve el equipo, recupera lo suyo y cobra lo que entre.</summary>
        public static PoliceRefusal EndShift(PlayerRole role, PoliceDuty duty, ref Backpack bag, bool atDesk,
            PoliceTuning tuning, out int paid)
        {
            paid = 0;
            if (!duty.OnDuty) return PoliceRefusal.NotOnDuty;
            if (!atDesk) return PoliceRefusal.TooFar;
            role?.EndPolice();
            CloseShift(duty, ref bag, tuning);
            paid = Pay(duty, bag);
            return PoliceRefusal.None;
        }

        /// <summary>Cobra lo que quedó pendiente (como vecino, en la mesa).</summary>
        public static PoliceRefusal Collect(PoliceDuty duty, Backpack bag, bool atDesk, out int paid)
        {
            paid = 0;
            if (!atDesk) return PoliceRefusal.TooFar;
            if (duty.OnDuty || duty.PendingPay <= 0) return PoliceRefusal.NothingToCollect;
            paid = Pay(duty, bag);
            return paid > 0 ? PoliceRefusal.None : PoliceRefusal.NoRoom;
        }

        /// <summary>Se fue de la Ciudad o de la partida estando de turno: recupera lo suyo y lo ganado queda pendiente.</summary>
        public static void Abandon(PoliceDuty duty, ref Backpack bag, PoliceTuning tuning)
        {
            if (!duty.OnDuty) return;
            CloseShift(duty, ref bag, tuning);
        }

        /// <summary>Suma lo ganado por una acción del turno (F3 parte C), sin pasar el tope.</summary>
        public static int Earn(PoliceDuty duty, int amount, PoliceTuning tuning)
        {
            if (!duty.OnDuty || amount <= 0) return 0;
            int room = Math.Max(0, tuning.ShiftCap - duty.ShiftEarnings);
            int added = Math.Min(amount, room);
            duty.ShiftEarnings += added;
            return added;
        }

        private static void CloseShift(PoliceDuty duty, ref Backpack bag, PoliceTuning tuning)
        {
            duty.OnDuty = false;
            duty.ReinforceLeft = 0f;
            duty.PendingPay += Math.Min(duty.ShiftEarnings, tuning.ShiftCap);
            duty.ShiftEarnings = 0;
            if (duty.Personal != null) bag = duty.Personal; // el bolso de la fuerza (y lo que tenga) queda en la comisaría
            duty.Personal = null;
        }

        private static int Pay(PoliceDuty duty, Backpack bag)
        {
            int amount = Math.Min(duty.PendingPay, bag.CashRoom);
            int paid = bag.AddCash(amount);
            duty.PendingPay -= paid;
            return paid;
        }
    }
}
