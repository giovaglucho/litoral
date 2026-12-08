using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class MarketSystemTests
    {
        private MarketTuning tuning;
        private Backpack bag;
        private Loadout loadout;

        [SetUp]
        public void SetUp()
        {
            tuning = new MarketTuning
            {
                MediumBagWidth = 6, MediumBagHeight = 4, MediumBagPrice = 5000,
                BigBagWidth = 7, BigBagHeight = 5, BigBagPrice = 15000,
                LockpicksPrice = 2500, LockpicksTimeFactor = 0.7f,
            };
            bag = new Backpack(5, 3);
            loadout = new Loadout();
        }

        [Test]
        public void ComprarLaMochilaMedianaCobraYAgrandaConservandoLoQueLleva()
        {
            bag.AddCash(8000);
            GridItem laptop = bag.Grid.TryPlace(new LootItem("Notebook", 900, 3, 2), 2, 1, false);
            Assert.IsNotNull(laptop);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.MediumBag, bag, loadout, tuning));
            Assert.AreEqual(3000, bag.Cash);
            Assert.AreEqual(6, bag.Grid.Width);
            Assert.AreEqual(4, bag.Grid.Height);
            Assert.AreEqual(1, bag.Grid.Count);
            Assert.AreEqual("Notebook", bag.Grid.ItemAt(2, 1).Item.Name);
        }

        [Test]
        public void SinEfectivoNoSeCompraYNoCambiaNada()
        {
            bag.AddCash(4999);
            Assert.AreEqual(MarketRefusal.NoCash, MarketSystem.Buy(MarketItem.MediumBag, bag, loadout, tuning));
            Assert.AreEqual(4999, bag.Cash);
            Assert.AreEqual(5, bag.Grid.Width);
        }

        [Test]
        public void ConElBolsoGrandeLaMedianaYaNoSeVende()
        {
            bag.AddCash(40000);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.BigBag, bag, loadout, tuning));
            Assert.AreEqual(MarketRefusal.Owned, MarketSystem.CanBuy(MarketItem.BigBag, bag, loadout, tuning));
            Assert.AreEqual(MarketRefusal.Smaller, MarketSystem.CanBuy(MarketItem.MediumBag, bag, loadout, tuning));
            Assert.AreEqual(25000, bag.Cash);
        }

        [Test]
        public void LaMochilaCompradaSigueDespuesDeCaerPreso()
        {
            bag.AddCash(5000);
            MarketSystem.Buy(MarketItem.MediumBag, bag, loadout, tuning);
            bag.Grid.TryAutoPlace(new LootItem("Celular", 100, 1, 2));
            bag.Clear();
            Assert.IsTrue(bag.Grid.IsEmpty);
            Assert.AreEqual(6, bag.Grid.Width);
        }

        [Test]
        public void LasGanzuasSeCompranUnaVezYAcortanLasGanzuasDelGolpe()
        {
            bag.AddCash(6000);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.Lockpicks, bag, loadout, tuning));
            Assert.IsTrue(loadout.Lockpicks);
            Assert.AreEqual(MarketRefusal.Owned, MarketSystem.Buy(MarketItem.Lockpicks, bag, loadout, tuning));
            Assert.AreEqual(3500, bag.Cash);

            var heist = new HeistTuning { DoorPickSeconds = 10f, CasePickSeconds = 5f, DoorForceSeconds = 2f };
            Assert.AreEqual(10f, heist.Duration(HeistAction.PickDoor), 0.001f);
            heist.PickTimeFactor = tuning.LockpicksTimeFactor;
            Assert.AreEqual(7f, heist.Duration(HeistAction.PickDoor), 0.001f);
            Assert.AreEqual(3.5f, heist.Duration(HeistAction.PickCase), 0.001f);
            Assert.AreEqual(2f, heist.Duration(HeistAction.ForceDoor), 0.001f);
        }
    }
}
