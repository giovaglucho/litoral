using Litoral.Simulation.Fencing;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>La plata como objeto de la grilla (sesión 19, tarea 3): pilas de una casilla de hasta $ 25.000.</summary>
    public sealed class CashItemTests
    {
        [Test]
        public void LaPlataSeApilaHasta25000PorCasilla()
        {
            var bag = new Backpack(5, 3);
            Assert.AreEqual(60000, bag.AddCash(60000));
            Assert.AreEqual(60000, bag.Cash);
            Assert.AreEqual(3, bag.Grid.Items.Count, "25.000 + 25.000 + 10.000");
            Assert.AreEqual(3, bag.Grid.UsedCells);
            Assert.AreEqual(60000, bag.TotalValue);
            Assert.AreEqual(0, bag.Grid.CountExceptCash);
            Assert.IsFalse(bag.Grid.HasLoot, "la plata no es botín para el reducidor");
        }

        [Test]
        public void SiNoHayLugarEntraSoloLoQueCabe()
        {
            var bag = new Backpack(1, 2);
            bag.Grid.TryPlace(new LootItem("Notebook", 900), 0, 0, false);
            Assert.AreEqual(25000, bag.CashRoom);
            Assert.AreEqual(25000, bag.AddCash(40000));
            Assert.AreEqual(0, bag.CashRoom);
            Assert.AreEqual(0, bag.AddCash(10));
        }

        [Test]
        public void PagarSacaDeLasPilasMasChicasYLiberaCasillas()
        {
            var bag = new Backpack(5, 3);
            bag.AddCash(25000);
            bag.Grid.Add(LootItem.Money, 3000); // se suma... a la pila llena no: va a otra casilla
            Assert.AreEqual(2, bag.Grid.Items.Count);
            Assert.IsTrue(bag.TakeCash(3000));
            Assert.AreEqual(1, bag.Grid.Items.Count, "se fue la pila de 3.000");
            Assert.IsFalse(bag.TakeCash(30000), "todo o nada");
            Assert.AreEqual(25000, bag.Cash);
        }

        [Test]
        public void AlCaerPresoSePierdeLaPlataConLoDemas()
        {
            var bag = new Backpack(5, 3);
            bag.AddCash(5000);
            bag.Grid.TryAutoPlace(new LootItem("Celular", 250));
            Assert.AreEqual(5250, bag.Clear());
            Assert.AreEqual(0, bag.Cash);
        }

        [Test]
        public void ElEsconditeNoDejaSacarMasDeLoQueEntra()
        {
            var stash = new CashStash(150000);
            stash.Put(80000);
            var bag = new Backpack(1, 2);
            bag.Grid.TryPlace(new LootItem("Notebook", 900), 0, 0, false);
            Assert.AreEqual(25000, ParadorSystem.Withdraw(stash, bag, 80000, out ParadorRefusal refusal));
            Assert.AreEqual(ParadorRefusal.None, refusal);
            Assert.AreEqual(55000, stash.Amount);
            Assert.AreEqual(0, ParadorSystem.Withdraw(stash, bag, 1000, out refusal));
            Assert.AreEqual(ParadorRefusal.NoRoom, refusal);
        }

        [Test]
        public void ElReducidorNoCompraPlataYPagaPocoPorLasFichas()
        {
            var tuning = new FenceTuning { PriceRate = 1f, ChipPrice = 10 };
            Assert.IsFalse(FenceSystem.CanOffer(LootItem.Money));
            var chip = new LootItem(LootItem.ChipPrefix + "$ 25.000", 25000, 1, 1, ItemRarity.Epic, 100);
            Assert.IsTrue(FenceSystem.CanOffer(chip));
            Assert.AreEqual(10, FenceSystem.PriceOf(chip, tuning));
            Assert.AreEqual(15, FenceSystem.PriceOf(chip, tuning, 1.5f));
        }
    }
}
