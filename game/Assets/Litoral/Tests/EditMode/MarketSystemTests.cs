using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class MarketSystemTests
    {
        private MarketTuning tuning;
        private Backpack bag;

        [SetUp]
        public void SetUp()
        {
            tuning = new MarketTuning
            {
                MediumBagWidth = 6, MediumBagHeight = 4, MediumBagPrice = 5000,
                BigBagWidth = 7, BigBagHeight = 5, BigBagPrice = 15000,
                LockpickPrice = 100, LockpickValue = 50, LockpickStack = 20, LockpickBulk = 5,
            };
            bag = new Backpack(5, 3);
        }

        [Test]
        public void ComprarLaMochilaMedianaCobraYAgrandaConservandoLoQueLleva()
        {
            bag.AddCash(8000);
            GridItem laptop = bag.Grid.TryPlace(new LootItem("Notebook", 900, 3, 2), 2, 1, false);
            Assert.IsNotNull(laptop);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.MediumBag, bag, tuning));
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
            Assert.AreEqual(MarketRefusal.NoCash, MarketSystem.Buy(MarketItem.MediumBag, bag, tuning));
            Assert.AreEqual(4999, bag.Cash);
            Assert.AreEqual(5, bag.Grid.Width);
        }

        [Test]
        public void ConElBolsoGrandeLaMedianaYaNoSeVende()
        {
            bag.AddCash(40000);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.BigBag, bag, tuning));
            Assert.AreEqual(MarketRefusal.Owned, MarketSystem.CanBuy(MarketItem.BigBag, bag, tuning));
            Assert.AreEqual(MarketRefusal.Smaller, MarketSystem.CanBuy(MarketItem.MediumBag, bag, tuning));
            Assert.AreEqual(25000, bag.Cash);
        }

        [Test]
        public void LaMochilaCompradaSigueDespuesDeCaerPreso()
        {
            bag.AddCash(5000);
            MarketSystem.Buy(MarketItem.MediumBag, bag, tuning);
            bag.Grid.TryAutoPlace(new LootItem("Celular", 100, 1, 2));
            bag.Clear();
            Assert.IsTrue(bag.Grid.IsEmpty);
            Assert.AreEqual(6, bag.Grid.Width);
        }

        [Test]
        public void LaGanzuaEsUnObjetoDeLaMochilaQueSeApila()
        {
            bag.AddCash(1000);
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.Lockpick, bag, tuning));
            Assert.AreEqual(MarketRefusal.None, MarketSystem.Buy(MarketItem.Lockpick, bag, tuning, 5));
            Assert.AreEqual(400, bag.Cash);
            Assert.AreEqual(6, bag.Grid.CountOf(LootItem.LockpickName));
            Assert.AreEqual(1, bag.Grid.Count, "una sola casilla con 6");
            Assert.AreEqual(6, bag.Grid.Items[0].Count);
            Assert.AreEqual(300, bag.Grid.TotalValue, "el reducidor paga $ 50 cada una");
            Assert.IsFalse(MarketSystem.Owns(MarketItem.Lockpick, bag, tuning));
            Assert.AreEqual(MarketRefusal.NoCash, MarketSystem.CanBuy(MarketItem.Lockpick, bag, tuning, 5));
            Assert.AreEqual(4, MarketSystem.Affordable(bag, tuning, 5));
        }

        [Test]
        public void SiLaMochilaEstaLlenaNoSeCompranGanzuas()
        {
            bag.AddCash(100000);
            for (int i = 0; i < 15; i++) bag.Grid.TryAutoPlace(new LootItem("Celular " + i, 100));
            Assert.AreEqual(MarketRefusal.NoRoom, MarketSystem.Buy(MarketItem.Lockpick, bag, tuning));
            Assert.AreEqual(0, MarketSystem.Affordable(bag, tuning, 5));
            Assert.AreEqual(100000, bag.Cash);
        }

        [Test]
        public void LasGanzuasSePierdenConLaMochilaAlCaerPreso()
        {
            bag.AddCash(500);
            MarketSystem.Buy(MarketItem.Lockpick, bag, tuning, 5);
            bag.Clear();
            Assert.AreEqual(0, bag.Grid.CountOf(LootItem.LockpickName));
        }
    }
}
