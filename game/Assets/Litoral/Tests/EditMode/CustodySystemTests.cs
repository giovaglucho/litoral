using Litoral.Simulation.Custody;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class CustodySystemTests
    {
        private const float Dt = 1f / 30f;

        private static CustodyTuning Tuning() => new CustodyTuning
        {
            MaxHealth = 100f,
            SurrenderSeconds = 1f,
            HandsDownSeconds = 1f,
            CancelSpeed = 0.5f,
            DownedSeconds = 10f,
            SurrenderFromDownSeconds = 1f,
            ReviveHealth = 30f,
            ReportSeconds = 2f,
            RespawnSeconds = 5f,
            AutoChooseSeconds = 15f,
        };

        private static void Run(RobberCustody custody, CustodyTuning tuning, float seconds, bool holding, float speed = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt) CustodySystem.Tick(custody, tuning, holding, speed, Dt);
        }

        [Test]
        public void Surrender_HoldingStillRaisesHands()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            Run(custody, tuning, 0.5f, true);
            Assert.AreEqual(CustodyStatus.Free, custody.Status);
            Assert.IsTrue(custody.HoldInProgress);
            Run(custody, tuning, 0.6f, true);
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Assert.IsTrue(custody.Helpless);
            Assert.IsTrue(custody.Immobile);
        }

        [Test]
        public void Surrender_MovingCancels()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            Run(custody, tuning, 2f, true, speed: 3f);
            Assert.AreEqual(CustodyStatus.Free, custody.Status);
        }

        [Test]
        public void HandsDown_NeedsReleasingAndHoldingAgain()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            Run(custody, tuning, 1.1f, true);
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Run(custody, tuning, 3f, true); // sigue apretada: no baja las manos
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Run(custody, tuning, 0.1f, false);
            Run(custody, tuning, 1.1f, true);
            Assert.AreEqual(CustodyStatus.Free, custody.Status);
        }

        [Test]
        public void Damage_ToZeroLeavesHimDowned_AndTheCounterEndsInAFall()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            CustodySystem.Damage(custody, tuning, 60f);
            Assert.AreEqual(40f, custody.Health, 1e-3f);
            CustodySystem.Damage(custody, tuning, 60f);
            Assert.AreEqual(CustodyStatus.Downed, custody.Status);
            Assert.IsTrue(custody.Helpless);
            bool fell = false;
            for (float t = 0f; t < 11f && !fell; t += Dt)
            {
                CustodySystem.Tick(custody, tuning, false, 0f, Dt);
                fell = custody.Events.Contains(CustodyEvent.Fell);
            }
            Assert.IsTrue(fell);
            CustodySystem.Fall(custody, new ArrestReport { LostValue = 500 });
            Assert.AreEqual(CustodyStatus.Fallen, custody.Status);
            Assert.AreEqual(ArrestReason.Fell, custody.Report.Reason);
        }

        [Test]
        public void Damage_ASurrenderedRobberIsNotHurt()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            Run(custody, tuning, 1.1f, true);
            CustodySystem.Damage(custody, tuning, 500f);
            Assert.AreEqual(100f, custody.Health);
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
        }

        [Test]
        public void Downed_CanSurrenderFromTheFloor_OrBeRevived()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            CustodySystem.Damage(custody, tuning, 100f);
            Run(custody, tuning, 1.1f, true);
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Assert.IsTrue(custody.SurrenderedOnFloor);
            Run(custody, tuning, 20f, false); // rendido en el piso ya no cae
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Assert.AreEqual(ArrestReason.CuffedWhileDowned, CustodySystem.Cuff(custody, new ArrestReport()));

            var other = new RobberCustody(tuning);
            CustodySystem.Damage(other, tuning, 100f);
            CustodySystem.Revive(other, tuning);
            Assert.AreEqual(CustodyStatus.Free, other.Status);
            Assert.AreEqual(30f, other.Health);
        }

        [Test]
        public void Cuff_ReasonDependsOnHowHeWas()
        {
            CustodyTuning tuning = Tuning();
            var running = new RobberCustody(tuning);
            Assert.AreEqual(ArrestReason.Caught, CustodySystem.Cuff(running, new ArrestReport()));
            var surrendered = new RobberCustody(tuning);
            Run(surrendered, tuning, 1.1f, true);
            Assert.AreEqual(ArrestReason.Surrendered, CustodySystem.Cuff(surrendered, new ArrestReport()));
            Assert.AreEqual(CustodyStatus.Cuffed, surrendered.Status);
            Assert.IsTrue(surrendered.InReport);
        }

        [Test]
        public void Report_ChooseAfterAWhile_ThenCountdown_ThenRespawn()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            CustodySystem.Cuff(custody, new ArrestReport());
            Assert.IsFalse(CustodySystem.Choose(custody, tuning, RespawnPlace.Parador), "todavía no: hay que ver el parte");
            Run(custody, tuning, 2.1f, false);
            Assert.IsFalse(CustodySystem.Choose(custody, tuning, RespawnPlace.Base), "no tiene base");
            Assert.IsTrue(CustodySystem.Choose(custody, tuning, RespawnPlace.Parador));
            Assert.IsFalse(custody.CanChoose);
            Run(custody, tuning, 4.8f, false);
            Assert.AreEqual(CustodyStatus.Cuffed, custody.Status);
            bool respawned = false;
            for (float t = 0f; t < 0.5f && !respawned; t += Dt)
            {
                CustodySystem.Tick(custody, tuning, false, 0f, Dt);
                respawned = custody.Events.Contains(CustodyEvent.Respawned);
            }
            Assert.IsTrue(respawned);
            Assert.AreEqual(CustodyStatus.Free, custody.Status);
            Assert.AreEqual(100f, custody.Health);
        }

        [Test]
        public void Report_ChoosesTheParadorByItself()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning) { HasBase = true };
            CustodySystem.Cuff(custody, new ArrestReport());
            Run(custody, tuning, 15.1f, false);
            Assert.AreEqual(RespawnPlace.Parador, custody.Choice);
        }

        [Test]
        public void Equipment_KeptOnlyWithHandsUp()
        {
            CustodyTuning tuning = Tuning();
            var custody = new RobberCustody(tuning);
            Assert.IsFalse(CustodySystem.KeepsEquipment(custody), "atrapado corriendo: pierde todo");
            Run(custody, tuning, 1.1f, true);
            Assert.AreEqual(CustodyStatus.Surrendered, custody.Status);
            Assert.IsTrue(CustodySystem.KeepsEquipment(custody), "con las manos arriba conserva el equipo");

            var downed = new RobberCustody(tuning);
            CustodySystem.Damage(downed, tuning, 500f);
            Assert.IsFalse(CustodySystem.KeepsEquipment(downed), "reducido en el piso sin rendirse: pierde todo");
            Run(downed, tuning, 1.1f, true);
            Assert.IsTrue(CustodySystem.KeepsEquipment(downed), "rendido desde el piso: lo conserva");
        }

        [Test]
        public void Backpack_LosingEquipmentGoesBackToTheStartingBag()
        {
            var bag = new Litoral.Simulation.Inventory.Backpack(5, 3);
            Assert.IsFalse(bag.Upgraded);
            Assert.IsFalse(bag.LoseEquipment());
            bag.Upgrade(7, 5);
            bag.Grid.TryAutoPlace(new Litoral.Simulation.Inventory.LootItem("Ganzúa", 50, 1, 1, Litoral.Simulation.Inventory.ItemRarity.Common, 20));
            bag.AddCash(900);
            Assert.IsTrue(bag.Upgraded);
            bag.Clear();
            Assert.AreEqual(7, bag.Grid.Width, "rendido: pierde lo de adentro y conserva el bolso");
            Assert.IsTrue(bag.LoseEquipment());
            Assert.AreEqual(5, bag.Grid.Width);
            Assert.AreEqual(3, bag.Grid.Height);
            Assert.IsFalse(bag.Upgraded);
        }
    }
}
