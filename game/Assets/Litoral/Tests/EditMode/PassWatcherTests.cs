using Litoral.Simulation.Mathematics;
using Litoral.Simulation.World;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class PassWatcherTests
    {
        // Un puente que va hacia el este: la línea del Paso cruza el tablero en X = 100, de Z = -10 a Z = 10.
        private static CityPass Bridge() =>
            new CityPass("El Puente", new Vec3(100f, 0f, -10f), new Vec3(100f, 0f, 10f), new Vec3(200f, 0f, 0f));

        [Test]
        public void SabeDeQueLadoEstaElCordon()
        {
            CityPass pass = Bridge();
            Assert.IsTrue(pass.IsOutside(new Vec3(120f, 6f, 0f)));
            Assert.IsFalse(pass.IsOutside(new Vec3(80f, 0f, 3f)));
        }

        [Test]
        public void CruzarHaciaAfueraEsSalirYAlReves()
        {
            CityPass pass = Bridge();
            Assert.AreEqual(1, pass.Crossing(new Vec3(99f, 0f, 0f), new Vec3(101f, 0f, 0f)));
            Assert.AreEqual(-1, pass.Crossing(new Vec3(101f, 0f, 0f), new Vec3(99f, 0f, 0f)));
            Assert.AreEqual(0, pass.Crossing(new Vec3(90f, 0f, 0f), new Vec3(95f, 0f, 0f)));
        }

        [Test]
        public void PasarPorFueraDeLosExtremosNoCuenta()
        {
            // Por debajo del puente, lejos de la línea (Z = 40): no es cruzar el Paso.
            Assert.AreEqual(0, Bridge().Crossing(new Vec3(99f, 0f, 40f), new Vec3(101f, 0f, 40f)));
        }

        [Test]
        public void ElVigiaAvisaUnaSolaVezPorCruce()
        {
            var watcher = new PassWatcher(new[] { Bridge() }, new Vec3(90f, 0f, 0f), inCity: true);
            Assert.AreEqual(PassCrossingKind.None, watcher.Update(new Vec3(99.5f, 0f, 0f)));
            Assert.AreEqual(PassCrossingKind.LeftCity, watcher.Update(new Vec3(100.5f, 0f, 0f)));
            Assert.IsFalse(watcher.InCity);
            Assert.AreEqual("El Puente", watcher.LastPass.Name);
            Assert.AreEqual(PassCrossingKind.None, watcher.Update(new Vec3(110f, 0f, 0f)));
            Assert.AreEqual(PassCrossingKind.EnteredCity, watcher.Update(new Vec3(95f, 0f, 1f)));
            Assert.IsTrue(watcher.InCity);
        }

        [Test]
        public void QuienArrancaEnElCordonEntraAlCruzar()
        {
            var watcher = new PassWatcher(new[] { Bridge() }, new Vec3(180f, 6f, 0f), inCity: false);
            Assert.AreEqual(PassCrossingKind.None, watcher.Update(new Vec3(130f, 6f, 0f)));
            Assert.AreEqual(PassCrossingKind.EnteredCity, watcher.Update(new Vec3(98f, 6f, 0f)));
        }

        [Test]
        public void ReubicarNoCuentaComoCruce()
        {
            var watcher = new PassWatcher(new[] { Bridge() }, new Vec3(90f, 0f, 0f), inCity: true);
            watcher.Teleport(new Vec3(150f, 0f, 0f), inCity: false);
            Assert.AreEqual(PassCrossingKind.None, watcher.Update(new Vec3(151f, 0f, 0f)));
            Assert.IsFalse(watcher.InCity);
        }
    }
}
