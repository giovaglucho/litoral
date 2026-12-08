using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Navigation;
using Litoral.Simulation.Police;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class GpsRouteTests
    {
        private static StreetGraph City() => StreetGraph.Grid(new[] { 0f, 100f, 200f }, new[] { 0f, 100f, 200f }, 0f);

        [Test]
        public void SameStreetGoesStraight()
        {
            var route = new GpsRoute();
            route.Plan(City(), new Vec3(10f, 0f, 2f), new Vec3(80f, 0f, 2f));
            Assert.AreEqual(4, route.Points.Count);
            Assert.AreEqual(74f, route.Length, 1f);
        }

        [Test]
        public void TurnsAtTheCornersAlongTheStreets()
        {
            var route = new GpsRoute();
            route.Plan(City(), new Vec3(50f, 0f, 0f), new Vec3(200f, 0f, 150f));
            // 50 m hasta la esquina (100,0), 100 hasta (200,0), 150 hacia el norte: 300 m
            Assert.AreEqual(300f, route.Length, 1f);
            foreach (Vec3 p in route.Points)
            {
                bool onStreet = p.X % 100f < 0.01f || p.Z % 100f < 0.01f;
                Assert.IsTrue(onStreet, "fuera de la calle: " + p);
            }
        }

        [Test]
        public void FollowingShortensTheRoute()
        {
            var route = new GpsRoute();
            route.Plan(City(), new Vec3(50f, 0f, 0f), new Vec3(200f, 0f, 150f));
            float before = route.Length;
            Assert.IsTrue(route.Follow(new Vec3(100f, 0f, 1f), 12f));
            Assert.Less(route.Length, before - 40f);
        }

        [Test]
        public void GoingTheWrongWayAsksToRecalculate()
        {
            var route = new GpsRoute();
            route.Plan(City(), new Vec3(50f, 0f, 0f), new Vec3(200f, 0f, 150f));
            Assert.IsFalse(route.Follow(new Vec3(50f, 0f, 60f), 12f));
        }

        [Test]
        public void ArrivesNearTheTarget()
        {
            var route = new GpsRoute();
            route.Plan(City(), new Vec3(50f, 0f, 0f), new Vec3(200f, 0f, 150f));
            Assert.IsFalse(route.Arrived(new Vec3(200f, 0f, 120f), 6f));
            Assert.IsTrue(route.Arrived(new Vec3(201f, 0f, 147f), 6f));
        }
    }
}
