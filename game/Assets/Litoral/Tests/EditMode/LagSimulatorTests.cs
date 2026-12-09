using Litoral.Net;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>La internet simulada demora y pierde, pero lo que no pierde lo entrega en orden.</summary>
    public sealed class LagSimulatorTests
    {
        [Test]
        public void LoQueLlegaJuntoSaleEnElMismoOrden()
        {
            var lag = new LagSimulator(3) { DelayMs = 75, JitterMs = 8 };
            for (byte i = 0; i < 20; i++) lag.Push(new[] { i }, 1.0, canDrop: false);
            for (byte i = 0; i < 20; i++)
            {
                Assert.IsTrue(lag.TryPop(2.0, out byte[] data));
                Assert.AreEqual(i, data[0], "un mensaje confiable viejo no puede pisar al nuevo");
            }
        }
    }
}
