using Litoral.Simulation.Fame;
using Litoral.Simulation.Groups;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F3 parte E: los grupos de hasta 3 y la fama que arranca según el grupo y sube por delitos.</summary>
    public sealed class CrewBookTests
    {
        private static CrewTuning Tuning() => new CrewTuning { MaxSize = 3, InviteDistance = 3f, InviteSeconds = 15f, VisitSeconds = 2400f, VisitWarnSeconds = 300f };

        internal static FameTuning Fame() => new FameTuning
        {
            PointsForLevel = new[] { 0f, 6f, 15f, 28f, 45f },
            EscapeBonus = 6f, ContainerPoints = 1f, SafePoints = 3f, CutPoints = 5f,
            SoloStartLevel = 4, PairStartLevel = 2, GroupStartLevel = 1,
            PriceFactor = new[] { 1f, 1.1f, 1.2f, 1.35f, 1.5f },
            CargoPriceFactor = new[] { 1f, 1.05f, 1.1f, 1.15f, 1.25f },
            ExtraLootChance = new[] { 0f, 0.1f, 0.2f, 0.35f, 0.5f },
        };

        [Test]
        public void ElGrupoSeArmaDeAUnoHastaTresYNoEntraUnCuarto()
        {
            var book = new CrewBook(Tuning());
            Assert.AreEqual(CrewRefusal.None, book.Invite(1, 2));
            Assert.AreEqual(1, book.SizeOf(1), "hasta que no acepta, juega solo");
            Assert.AreEqual(2, book.InvitedBy(1));
            Assert.AreEqual(1, book.InviteFrom(2));
            Assert.AreEqual(CrewRefusal.None, book.Answer(2, true));
            Assert.AreEqual(2, book.SizeOf(1));
            Assert.IsTrue(book.SameGroup(1, 2));

            Assert.AreEqual(CrewRefusal.None, book.Invite(2, 3), "cualquiera del grupo puede invitar");
            Assert.AreEqual(CrewRefusal.None, book.Answer(3, true));
            Assert.AreEqual(3, book.SizeOf(3));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, book.Members(1));

            Assert.AreEqual(CrewRefusal.Full, book.Invite(1, 4));
            Assert.AreEqual(CrewRefusal.HasGroup, book.Invite(4, 1), "el otro ya tiene grupo");
            Assert.AreEqual(CrewRefusal.NoOne, book.Invite(4, 4));
        }

        [Test]
        public void RechazarYVencerseNoArmanNadaYDejarElGrupoLoDeshace()
        {
            var book = new CrewBook(Tuning());
            book.Invite(1, 2);
            Assert.AreEqual(CrewRefusal.None, book.Answer(2, false));
            Assert.AreEqual(1, book.SizeOf(2));
            Assert.AreEqual(CrewRefusal.NoInvite, book.Answer(2, true), "ya contestó");

            book.Invite(1, 3);
            book.Tick(16f);
            Assert.AreEqual(0, book.InviteFrom(3), "se venció");
            Assert.AreEqual(CrewRefusal.NoInvite, book.Answer(3, true));

            book.Invite(1, 2);
            book.Answer(2, true);
            book.Invite(1, 3);
            book.Answer(3, true);
            book.Leave(3);
            Assert.AreEqual(2, book.SizeOf(1), "quedan dos");
            Assert.AreEqual(CrewRefusal.None, book.Leave(1));
            Assert.AreEqual(1, book.SizeOf(2), "uno solo no es grupo");
            Assert.AreEqual(0, book.GroupOf(2));
            Assert.AreEqual(CrewRefusal.NoGroup, book.Leave(2));
        }

        [Test]
        public void LaFamaArrancaConElGrupoDelPasamontanasYSubePorDelitos()
        {
            FameTuning tuning = Fame();
            var state = new FameState(tuning, 1);
            FameSystem.Start(state, 3, tuning);
            Assert.AreEqual(1, state.Level, "grupo de 3 arranca en 1");
            FameSystem.Crime(state, tuning.ContainerPoints, tuning);
            FameSystem.Crime(state, tuning.EscapeBonus, tuning);
            Assert.AreEqual(2, state.Level, "7 puntos: nivel 2");
            FameSystem.Start(state, 1, tuning);
            Assert.AreEqual(2, state.Level, "ya sumó: cambiar de grupo no le baja la fama");
            FameSystem.Reset(state, tuning);
            Assert.AreEqual(1, state.Level, "al caer vuelve al arranque de su grupo");
            FameSystem.Start(state, 1, tuning);
            Assert.AreEqual(4, state.Level, "vuelve a empezar solo: arranca en 4");
            FameSystem.Crime(state, 17f, tuning);
            Assert.AreEqual(5, state.Level);
            Assert.AreEqual(0.5f, FameSystem.ExtraLootChance(state, tuning));
        }
    }
}
