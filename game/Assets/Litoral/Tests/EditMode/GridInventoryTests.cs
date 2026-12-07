using Litoral.Simulation.Inventory;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class GridInventoryTests
    {
        private static readonly LootItem Phone = new LootItem("Celular", 100, 1, 2);
        private static readonly LootItem Laptop = new LootItem("Notebook", 900, 3, 2);
        private static readonly LootItem Watch = new LootItem("Reloj", 300);

        [Test]
        public void Place_RespectsBordersAndOtherItems()
        {
            var grid = new GridInventory(4, 3);
            Assert.IsNotNull(grid.TryPlace(Laptop, 0, 0, false));
            Assert.IsNull(grid.TryPlace(Watch, 2, 1, false), "esa celda ya la ocupa la notebook");
            Assert.IsNull(grid.TryPlace(Phone, 3, 2, false), "se sale por abajo");
            Assert.IsNotNull(grid.TryPlace(Phone, 3, 0, false));
            Assert.AreSame(grid.Items[0], grid.ItemAt(2, 1));
            Assert.IsNull(grid.ItemAt(0, 2));
            Assert.AreEqual(8, grid.UsedCells);
            Assert.AreEqual(1000, grid.TotalValue);
        }

        [Test]
        public void AutoPlace_RotatesWhenItOnlyFitsTurned()
        {
            var grid = new GridInventory(2, 3);
            GridItem placed = grid.TryAutoPlace(Laptop);
            Assert.IsNotNull(placed);
            Assert.IsTrue(placed.Rotated);
            Assert.AreEqual(2, placed.Width);
            Assert.AreEqual(3, placed.Height);
            Assert.IsNull(grid.TryAutoPlace(Watch), "ya está llena");
        }

        [Test]
        public void Move_WithinAndBetweenGrids()
        {
            var shelf = new GridInventory(4, 3);
            var bag = new GridInventory(3, 2);
            GridItem phone = shelf.TryPlace(Phone, 0, 0, false);
            Assert.IsTrue(GridInventory.TryMove(shelf, phone, shelf, 1, 1, false), "se puede correr dentro de la misma grilla");
            Assert.AreEqual(1, phone.X);

            Assert.IsTrue(GridInventory.TryMove(shelf, phone, bag, 0, 0, true), "girado entra acostado");
            Assert.AreEqual(0, shelf.Count);
            Assert.AreEqual(2, bag.Items[0].Width);

            GridItem laptop = shelf.TryPlace(Laptop, 0, 0, false);
            Assert.IsFalse(GridInventory.TryQuickMove(shelf, laptop, bag), "no hay lugar");
            Assert.AreEqual(1, shelf.Count, "si no entra, se queda donde estaba");
        }

        [Test]
        public void MoveAll_PutsBigOnesFirst_AndLeavesWhatDoesNotFit()
        {
            var shelf = new GridInventory(5, 4);
            shelf.TryAutoPlace(Watch);
            shelf.TryAutoPlace(Watch);
            shelf.TryAutoPlace(Laptop);
            shelf.TryAutoPlace(Phone);
            var bag = new GridInventory(3, 3);
            int moved = GridInventory.MoveAll(shelf, bag);
            Assert.AreEqual(3, moved, "entran la notebook, el celular acostado y un reloj");
            Assert.AreEqual(1, shelf.Count);
        }

        [Test]
        public void Backpack_CashIsSeparate_AndArrestLosesEverything()
        {
            var backpack = new Backpack(5, 3);
            backpack.AddCash(2000);
            backpack.Grid.TryAutoPlace(Laptop);
            Assert.AreEqual(2900, backpack.TotalValue);
            Assert.AreEqual(2900, backpack.Clear());
            Assert.IsTrue(backpack.IsEmpty);
        }
    }
}
