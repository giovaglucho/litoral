using Litoral.Simulation.Diagnostics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public class FrameTimeStatsTests
    {
        [Test]
        public void SteadySixtyFpsGivesSixtyEverywhere()
        {
            var stats = new FrameTimeStats();
            for (int i = 0; i < 600; i++) stats.Add(1.0 / 60.0);

            Assert.AreEqual(60.0, stats.AverageFps, 1e-6);
            Assert.AreEqual(60.0, stats.MinFps, 1e-6);
            Assert.AreEqual(60.0, stats.OnePercentLowFps, 1e-6);
        }

        [Test]
        public void OneSlowFrameLowersMinimumAndOnePercentButBarelyTheAverage()
        {
            var stats = new FrameTimeStats();
            for (int i = 0; i < 99; i++) stats.Add(0.01);   // 100 FPS
            stats.Add(0.05);                                  // un tirón de 20 FPS

            Assert.AreEqual(20.0, stats.MinFps, 1e-6);
            Assert.AreEqual(20.0, stats.OnePercentLowFps, 1e-6);
            Assert.AreEqual(100.0 / 1.04, stats.AverageFps, 1e-6);
        }

        [Test]
        public void InvalidDurationsAreIgnored()
        {
            var stats = new FrameTimeStats();
            stats.Add(0);
            stats.Add(-1);
            stats.Add(double.NaN);
            stats.Add(0.02);

            Assert.AreEqual(1, stats.Count);
            Assert.AreEqual(50.0, stats.AverageFps, 1e-6);
        }

        [Test]
        public void EmptyStatsReportZero()
        {
            var stats = new FrameTimeStats();
            Assert.AreEqual(0.0, stats.AverageFps);
            Assert.AreEqual(0.0, stats.MinFps);
            Assert.AreEqual(0.0, stats.OnePercentLowFps);
        }
    }
}
