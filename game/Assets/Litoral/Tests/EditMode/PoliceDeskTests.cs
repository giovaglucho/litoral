using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.Roles;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte B: la mesa de entradas de la comisaría (cupo, equipo, turno y cobro) y las marcas de alarma.</summary>
    public sealed class PoliceDeskTests
    {
        private static readonly RoleTuning Roles = new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.5f };

        private static PoliceTuning Tuning() => new PoliceTuning
        {
            Slots = 4, DeskDistance = 2f, BagWidth = 4, BagHeight = 2, ShiftCap = 1000000, AlarmMarkMinutes = 10f,
        };

        private static PlayerRole Neighbor() => new PlayerRole(Roles, inCity: true);

        private static Backpack PersonalBag()
        {
            var bag = new Backpack(5, 3);
            bag.AddCash(7000);
            return bag;
        }

        [Test]
        public void UnVecinoSeAnotaDejaSuMochilaYSaleConElBolsoDeLaFuerza()
        {
            PlayerRole role = Neighbor();
            var duty = new PoliceDuty();
            Backpack bag = PersonalBag();
            Backpack personal = bag;
            Assert.AreEqual(PoliceRefusal.None, PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, Tuning()));
            Assert.AreEqual(CityRole.Police, role.Role);
            Assert.IsTrue(duty.OnDuty);
            Assert.AreSame(personal, duty.Personal, "su mochila queda guardada");
            Assert.AreEqual(4, bag.Grid.Width);
            Assert.AreEqual(0, bag.Cash, "el bolso de la fuerza viene vacío");
        }

        [Test]
        public void SoloSeAnotaUnVecinoCercaDeLaMesaYConCupo()
        {
            var duty = new PoliceDuty();
            Backpack bag = PersonalBag();
            Assert.AreEqual(PoliceRefusal.TooFar, PoliceDeskSystem.SignUp(Neighbor(), duty, ref bag, 0, false, Tuning()));
            var robber = new PlayerRole(Roles, inCity: true, maskOn: true);
            Assert.AreEqual(PoliceRefusal.NotNeighbor, PoliceDeskSystem.SignUp(robber, duty, ref bag, 0, true, Tuning()));
            var outside = new PlayerRole(Roles, inCity: false);
            Assert.AreEqual(PoliceRefusal.NotNeighbor, PoliceDeskSystem.SignUp(outside, duty, ref bag, 0, true, Tuning()));
            Assert.AreEqual(PoliceRefusal.Full, PoliceDeskSystem.SignUp(Neighbor(), duty, ref bag, 4, true, Tuning()), "los 4 cupos ocupados");
            Assert.IsFalse(duty.OnDuty);
            Assert.AreEqual(7000, bag.Cash, "no le tocaron la mochila");
        }

        [Test]
        public void DeTurnoNoSePonePasamontanas()
        {
            PlayerRole role = Neighbor();
            var duty = new PoliceDuty();
            Backpack bag = PersonalBag();
            PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, Tuning());
            for (int i = 0; i < 60; i++) role.Tick(true, 0f, 1f / 30f);
            Assert.IsFalse(role.MaskOn);
            Assert.IsTrue(role.IsPolice);
            Assert.IsFalse(role.CanSellLoot);
        }

        [Test]
        public void AlTerminarElTurnoRecuperaLoSuyoYCobraConTope()
        {
            PlayerRole role = Neighbor();
            var duty = new PoliceDuty();
            Backpack bag = PersonalBag();
            PoliceTuning tuning = Tuning();
            tuning.ShiftCap = 30000;
            PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, tuning);
            Assert.AreEqual(12000, PoliceDeskSystem.Earn(duty, 12000, tuning));
            Assert.AreEqual(18000, PoliceDeskSystem.Earn(duty, 25000, tuning), "no pasa del tope");
            Assert.AreEqual(PoliceRefusal.TooFar, PoliceDeskSystem.EndShift(role, duty, ref bag, false, tuning, out _));
            Assert.AreEqual(PoliceRefusal.None, PoliceDeskSystem.EndShift(role, duty, ref bag, true, tuning, out int paid));
            Assert.AreEqual(30000, paid);
            Assert.AreEqual(CityRole.Neighbor, role.Role);
            Assert.AreEqual(5, bag.Grid.Width, "volvió su mochila");
            Assert.AreEqual(37000, bag.Cash);
            Assert.AreEqual(0, duty.PendingPay);
        }

        [Test]
        public void SiNoEntraLaPlataQuedaPendienteYNoSeEmpiezaOtroTurnoSinCobrar()
        {
            PlayerRole role = Neighbor();
            var duty = new PoliceDuty();
            var bag = new Backpack(1, 1);
            bag.AddCash(20000);
            PoliceTuning tuning = Tuning();
            PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, tuning);
            PoliceDeskSystem.Earn(duty, 15000, tuning);
            PoliceDeskSystem.EndShift(role, duty, ref bag, true, tuning, out int paid);
            Assert.AreEqual(5000, paid, "una casilla junta hasta $ 25.000");
            Assert.AreEqual(10000, duty.PendingPay);
            Assert.AreEqual(PoliceRefusal.Unpaid, PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, tuning));
            Assert.AreEqual(PoliceRefusal.NoRoom, PoliceDeskSystem.Collect(duty, bag, true, out _));
            bag.TakeCash(20000);
            Assert.AreEqual(PoliceRefusal.None, PoliceDeskSystem.Collect(duty, bag, true, out paid));
            Assert.AreEqual(10000, paid);
            Assert.AreEqual(PoliceRefusal.None, PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, tuning));
        }

        [Test]
        public void SiSeVaDeTurnoRecuperaLoSuyoYLoGanadoQuedaParaCobrar()
        {
            PlayerRole role = Neighbor();
            var duty = new PoliceDuty();
            Backpack bag = PersonalBag();
            PoliceTuning tuning = Tuning();
            PoliceDeskSystem.SignUp(role, duty, ref bag, 0, true, tuning);
            PoliceDeskSystem.Earn(duty, 9000, tuning);
            role.LeaveCity();
            PoliceDeskSystem.Abandon(duty, ref bag, tuning);
            Assert.IsFalse(duty.OnDuty);
            Assert.AreEqual(7000, bag.Cash);
            Assert.AreEqual(9000, duty.PendingPay);
            Assert.AreEqual(CityRole.None, role.Role);
        }

        [Test]
        public void LaMarcaDeAlarmaContieneElLugarPeroNoEstaCentradaYSeVa()
        {
            var radio = new PoliceRadio();
            var place = new Vec3(100f, 0f, 50f);
            AlarmMark mark = radio.Alarm(place, "el kiosco", 60f, 10.0, 0.25f, 1f);
            Assert.Less((mark.Center - place).HorizontalLength, mark.Radius, "el lugar queda adentro del círculo");
            Assert.Greater((mark.Center - place).HorizontalLength, 1f, "no dice la dirección exacta");
            Assert.AreEqual(1, radio.Log.Count);
            radio.Expire(10.0 + 9 * 60, 10f);
            Assert.AreEqual(1, radio.Marks.Count);
            radio.Expire(10.0 + 11 * 60, 10f);
            Assert.AreEqual(0, radio.Marks.Count);
            Assert.AreEqual(1, radio.Log.Count, "el registro queda");
        }
    }
}
