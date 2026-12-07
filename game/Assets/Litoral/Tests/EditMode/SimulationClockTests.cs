using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class SimulationClockTests
    {
        [Test]
        public void OneSecondAt30HzProduces30Ticks()
        {
            var clock = new SimulationClock(ticksPerSecond: 30, maxTicksPerAdvance: 100);

            int ticks = 0;
            for (int frame = 0; frame < 60; frame++)
            {
                ticks += clock.Advance(1.0 / 60.0);
            }

            Assert.AreEqual(30, ticks);
            Assert.AreEqual(30, clock.CurrentTick);
        }

        [Test]
        public void LeftoverTimeIsCarriedToNextAdvance()
        {
            var clock = new SimulationClock(ticksPerSecond: 10, maxTicksPerAdvance: 100);

            Assert.AreEqual(0, clock.Advance(0.05));
            Assert.AreEqual(1, clock.Advance(0.05));
        }

        [Test]
        public void LongStallIsCappedToAvoidSpiral()
        {
            var clock = new SimulationClock(ticksPerSecond: 30, maxTicksPerAdvance: 8);

            Assert.AreEqual(8, clock.Advance(5.0));
            Assert.AreEqual(0, clock.Advance(0.0));
        }

        [Test]
        public void InterpolationAlphaIsTheFractionOfTheNextTick()
        {
            var clock = new SimulationClock(ticksPerSecond: 10, maxTicksPerAdvance: 100);

            clock.Advance(0.125);

            Assert.AreEqual(1, clock.CurrentTick);
            Assert.AreEqual(0.25f, clock.InterpolationAlpha, 1e-4f);
        }
    }
}
