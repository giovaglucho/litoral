using Litoral.Simulation.Roles;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class PlayerRoleTests
    {
        private const float Step = 1f / 30f;

        private static RoleTuning Tuning() => new RoleTuning { MaskOnSeconds = 1f, MaskOffSeconds = 0.5f, CancelSpeed = 0.6f };

        /// <summary>Mantiene la tecla quieto durante <paramref name="seconds"/> y devuelve el último evento distinto de None.</summary>
        private static RoleEvent Hold(PlayerRole role, float seconds, float speed = 0f)
        {
            RoleEvent last = RoleEvent.None;
            for (float t = 0f; t < seconds; t += Step)
            {
                RoleEvent e = role.Tick(true, speed, Step);
                if (e != RoleEvent.None) last = e;
            }
            return last;
        }

        [Test]
        public void EnElCordonNoHayRoles()
        {
            var role = new PlayerRole(Tuning(), inCity: false);
            Assert.AreEqual(CityRole.None, role.Role);
            Assert.AreEqual(RoleEvent.MaskOn, Hold(role, 1.2f));
            Assert.AreEqual(CityRole.None, role.Role);
        }

        [Test]
        public void EntrarACaraDescubiertaEsSerVecino()
        {
            var role = new PlayerRole(Tuning(), inCity: false);
            Assert.AreEqual(RoleEvent.BecameNeighbor, role.EnterCity());
            Assert.AreEqual(CityRole.Neighbor, role.Role);
            Assert.IsFalse(role.CanRob);
            Assert.IsFalse(role.CanUseWeapons);
            Assert.IsTrue(role.CanOpenBankAccount);
            Assert.IsFalse(role.PoliceMayHarm);
        }

        [Test]
        public void PonerseElPasamontanasEnLaCiudadEsSerLadron()
        {
            var role = new PlayerRole(Tuning(), inCity: true);
            Assert.AreEqual(RoleEvent.BecameRobber, Hold(role, 1.2f));
            Assert.AreEqual(CityRole.Robber, role.Role);
            Assert.IsTrue(role.MaskOn);
            Assert.IsTrue(role.CanRob);
            Assert.IsFalse(role.CanOpenBankAccount);
            Assert.IsTrue(role.PoliceMayHarm);
            Assert.IsTrue(role.DisconnectCountsAsFall);
        }

        [Test]
        public void SacarseElPasamontanasNoAlcanza()
        {
            var role = new PlayerRole(Tuning(), inCity: true);
            Hold(role, 1.2f);
            role.Tick(false, 0f, Step);
            Assert.AreEqual(RoleEvent.MaskOff, Hold(role, 0.7f));
            Assert.IsFalse(role.MaskOn);
            Assert.AreEqual(CityRole.Robber, role.Role);
        }

        [Test]
        public void SoloSalirDeLaCiudadTerminaElSerLadron()
        {
            var role = new PlayerRole(Tuning(), inCity: true);
            Hold(role, 1.2f);
            role.Tick(false, 0f, Step);
            Hold(role, 0.7f);
            Assert.AreEqual(RoleEvent.RoleCleared, role.LeaveCity());
            Assert.AreEqual(CityRole.None, role.Role);
            Assert.AreEqual(RoleEvent.BecameNeighbor, role.EnterCity());
        }

        [Test]
        public void EntrarConElPasamontanasPuestoEsEntrarComoLadron()
        {
            var role = new PlayerRole(Tuning(), inCity: false, maskOn: true);
            Assert.AreEqual(RoleEvent.BecameRobber, role.EnterCity());
        }

        [Test]
        public void SoltarLaTeclaOMoverseCancela()
        {
            var role = new PlayerRole(Tuning(), inCity: true);
            Assert.AreEqual(RoleEvent.MaskStarted, Hold(role, 0.5f));
            Assert.AreEqual(RoleEvent.MaskCancelled, role.Tick(false, 0f, Step));
            Assert.AreEqual(0f, role.MaskProgress);
            Hold(role, 0.5f);
            Assert.AreEqual(RoleEvent.MaskCancelled, role.Tick(true, 3f, Step));
            Assert.IsFalse(role.MaskOn);
            Assert.AreEqual(CityRole.Neighbor, role.Role);
        }

        [Test]
        public void HaySoltarLaTeclaParaVolverAEmpezar()
        {
            var role = new PlayerRole(Tuning(), inCity: true);
            Hold(role, 3f);
            Assert.IsTrue(role.MaskOn);
        }
    }
}
