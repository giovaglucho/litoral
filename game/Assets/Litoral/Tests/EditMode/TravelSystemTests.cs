using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class TravelSystemTests
    {
        private const float Dt = 1f / 30f;

        [Test]
        public void ElViajeMueveALaMitadYLlegaAlFinal()
        {
            var tuning = new ParadorTuning { TravelSeconds = 2f };
            var state = new TravelState();
            Assert.IsTrue(TravelSystem.Start(state, TravelDestination.Parador, tuning));
            float teleportAt = -1f, arrivedAt = -1f;
            for (float t = Dt; t < 3f; t += Dt)
            {
                TravelEvent e = TravelSystem.Tick(state, Dt);
                if (e == TravelEvent.Teleport) teleportAt = t;
                if (e == TravelEvent.Arrived) arrivedAt = t;
            }
            Assert.AreEqual(1f, teleportAt, 0.05f);
            Assert.AreEqual(2f, arrivedAt, 0.05f);
            Assert.IsFalse(state.Active);
            Assert.AreEqual(TravelDestination.Parador, state.Destination);
        }

        [Test]
        public void NoSeEmpiezaOtroViajeMientrasDura()
        {
            var tuning = new ParadorTuning { TravelSeconds = 2f };
            var state = new TravelState();
            TravelSystem.Start(state, TravelDestination.Parador, tuning);
            Assert.IsFalse(TravelSystem.Start(state, TravelDestination.Ciudad, tuning));
            Assert.AreEqual(TravelDestination.Parador, state.Destination);
        }

        [Test]
        public void UnViajeSinDuracionIgualMueveYLlega()
        {
            var state = new TravelState();
            TravelSystem.Start(state, TravelDestination.Ciudad, new ParadorTuning { TravelSeconds = 0f });
            Assert.AreEqual(TravelEvent.Teleport, TravelSystem.Tick(state, Dt));
            Assert.AreEqual(TravelEvent.Arrived, TravelSystem.Tick(state, Dt));
        }
    }
}
