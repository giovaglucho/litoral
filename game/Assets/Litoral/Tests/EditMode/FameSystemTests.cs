using Litoral.Simulation.Fame;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class FameSystemTests
    {
        private const float Dt = 1f / 30f;
        private FameTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = new FameTuning
            {
                PointsForLevel = new[] { 0f, 10f, 30f, 60f, 100f },
                PointsPerSecond = 1f,
                EscapeBonus = 15f,
                SoloStartLevel = 3,
                PairStartLevel = 2,
                GroupStartLevel = 1,
                CargoPriceFactor = new[] { 1f, 1.05f, 1.1f, 1.15f, 1.25f },
                PriceFactor = new[] { 1f, 1.1f, 1.2f, 1.35f, 1.5f },
                ExtraLootChance = new[] { 0f, 0.1f, 0.2f, 0.35f, 0.5f },
                PoliceResponseFactor = new[] { 1f, 0.95f, 0.9f, 0.8f, 0.7f },
            };
        }

        private static bool Run(FameState state, FameTuning tuning, float seconds, bool robber)
        {
            bool levelUp = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                FameSystem.Tick(state, robber, tuning, Dt);
                if (state.Events.Contains(FameEvent.LevelUp)) levelUp = true;
            }
            return levelUp;
        }

        [Test]
        public void Pair_StartsInBetween()
        {
            var pair = new FameState(tuning, groupSize: 2);
            Assert.AreEqual(2, pair.Level);
            Assert.IsFalse(pair.Solo);
            Assert.AreEqual(1, new FameState(tuning, groupSize: 3).Level);
            Assert.AreEqual(3, new FameState(tuning, groupSize: 1).Level);
        }

        [Test]
        public void Pair_WithoutData_StartsLikeAGroup()
        {
            tuning.PairStartLevel = 0;
            Assert.AreEqual(1, new FameState(tuning, groupSize: 2).Level);
        }

        [Test]
        public void Cargo_HasItsOwnSmallerScale()
        {
            var state = new FameState(tuning, groupSize: 1);
            Assert.AreEqual(3, state.Level);
            Assert.AreEqual(1.1f, FameSystem.CargoPriceFactor(state, tuning), 0.0001f);
            Assert.AreEqual(1.2f, FameSystem.PriceFactor(state, tuning), 0.0001f);
        }

        [Test]
        public void Solo_StartsHigh_Group_StartsAtOne()
        {
            Assert.AreEqual(3, new FameState(tuning, solo: true).Level);
            Assert.AreEqual(1, new FameState(tuning, solo: false).Level);
        }

        [Test]
        public void RisesOnlyWhileRobberInTheCity()
        {
            var state = new FameState(tuning, solo: false);
            Run(state, tuning, 20f, robber: false);
            Assert.AreEqual(1, state.Level);
            bool up = Run(state, tuning, 10.1f, robber: true);
            Assert.IsTrue(up);
            Assert.AreEqual(2, state.Level);
            Assert.AreEqual(0.0f, FameSystem.Progress(state, tuning), 0.02f);
            Run(state, tuning, 10f, robber: true);
            Assert.AreEqual(0.5f, FameSystem.Progress(state, tuning), 0.02f);
        }

        [Test]
        public void EscapeBonus_CanJumpLevels_AndStopsAtFive()
        {
            var state = new FameState(tuning, solo: true);
            tuning.EscapeBonus = 100f;
            FameSystem.Escaped(state, tuning);
            Assert.AreEqual(5, state.Level);
            Assert.AreEqual(2, state.Events.FindAll(e => e == FameEvent.LevelUp).Count);
            Assert.AreEqual(1f, FameSystem.Progress(state, tuning));
        }

        [Test]
        public void Reset_GoesBackToTheStartLevel_AndEffectsFollowTheLevel()
        {
            var state = new FameState(tuning, solo: true);
            FameSystem.Escaped(state, tuning);
            FameSystem.Escaped(state, tuning);
            Assert.AreEqual(4, state.Level);
            Assert.AreEqual(1.35f, FameSystem.PriceFactor(state, tuning));
            Assert.AreEqual(0.35f, FameSystem.ExtraLootChance(state, tuning));
            Assert.AreEqual(0.8f, FameSystem.PoliceResponseFactor(state, tuning));
            FameSystem.Reset(state, tuning);
            Assert.AreEqual(3, state.Level);
            Assert.AreEqual(30f, state.Points);
            Assert.IsTrue(state.Events.Contains(FameEvent.Reset));
        }
    }
}
