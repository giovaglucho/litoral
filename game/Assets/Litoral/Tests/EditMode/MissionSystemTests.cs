using Litoral.Simulation.Missions;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class MissionSystemTests
    {
        [Test]
        public void PasosEnOrdenUnoPorTick()
        {
            MissionState state = MissionSystem.NewLifeMission();
            Assert.AreEqual(MissionGoal.TalkToOwner, state.Current);
            MissionSystem.Tick(state, new MissionFacts { TalkedToOwner = true });
            Assert.AreEqual(1, state.Step);
            Assert.Contains(MissionEvent.StepCompleted, state.Events);
            MissionSystem.Tick(state, default);
            Assert.AreEqual(1, state.Step, "sin nada nuevo no avanza");
            Assert.IsEmpty(state.Events);
        }

        [Test]
        public void LoHechoAntesSeTildaCuandoLeToca()
        {
            MissionState state = MissionSystem.NewLifeMission();
            // Se puso el pasamontañas y vendió antes de hablar con el dueño.
            MissionSystem.Tick(state, new MissionFacts { Masked = true, Sold = true });
            Assert.AreEqual(0, state.Step);
            MissionSystem.Tick(state, new MissionFacts { TalkedToOwner = true });
            MissionSystem.Tick(state, new MissionFacts { ReachedCity = true });
            MissionSystem.Tick(state, default);
            Assert.AreEqual(3, state.Step, "el pasamontañas ya estaba");
            Assert.AreEqual(MissionGoal.TakeLoot, state.Current);
        }

        [Test]
        public void VolverAlRefugioCuentaSoloAhora()
        {
            MissionState state = MissionSystem.NewLifeMission();
            var all = new MissionFacts
            {
                TalkedToOwner = true, ReachedCity = true, Masked = true, LootInBag = true, Sold = true, CashCollected = true,
                AtRefuge = true,
            };
            for (int i = 0; i < 6; i++) MissionSystem.Tick(state, all);
            Assert.AreEqual(MissionGoal.ReturnToRefuge, state.Current);
            MissionSystem.Tick(state, default);
            Assert.IsTrue(state.Active, "haber estado en el Parador al principio no alcanza");
            MissionSystem.Tick(state, new MissionFacts { AtRefuge = true });
            Assert.IsTrue(state.Completed);
            Assert.Contains(MissionEvent.Completed, state.Events);
            Assert.IsNull(state.Current);
            Assert.IsTrue(state.Done(6));
        }

        [Test]
        public void SaltearYVolverAEmpezar()
        {
            MissionState state = MissionSystem.NewLifeMission();
            MissionSystem.Tick(state, new MissionFacts { TalkedToOwner = true, ReachedCity = true });
            MissionSystem.Skip(state);
            Assert.IsFalse(state.Active);
            MissionSystem.Tick(state, new MissionFacts { Masked = true });
            Assert.AreEqual(1, state.Step, "salteada no avanza");
            MissionSystem.Restart(state);
            Assert.IsTrue(state.Active);
            Assert.AreEqual(0, state.Step);
            MissionSystem.Tick(state, new MissionFacts { TalkedToOwner = true });
            MissionSystem.Tick(state, default);
            Assert.AreEqual(1, state.Step, "lo de antes de empezar de nuevo se olvida");
        }
    }
}
