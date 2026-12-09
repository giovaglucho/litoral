using Litoral.Simulation.Characters;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Trash;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class TrashSystemTests
    {
        private const float Dt = 1f / 30f;

        private TrashTuning tuning;
        private TrashState state;
        private Backpack bag;
        private CharacterState player;

        [SetUp]
        public void SetUp()
        {
            tuning = new TrashTuning { RevealSeconds = 1.1f, RefillSeconds = 600f, MinItems = 3, MaxItems = 3 };
            tuning.Loot.Add(new TrashLoot { Name = "Basura", Kind = TrashLootKind.Item, Weight = 1f, MinValue = 10, MaxValue = 10, Width = 2, Height = 1, StackLimit = 50, MinCount = 3, MaxCount = 8 });
            tuning.PackageContents.Add(new TrashLoot { Name = "Celular", Kind = TrashLootKind.Item, MinValue = 9000, MaxValue = 9000, Rarity = ItemRarity.Uncommon });
            state = new TrashState(7);
            TrashSystem.AddBin(state, "c1", new Vec3(0f, 0f, 0f), tuning);
            bag = new Backpack(5, 3);
            player = new CharacterState { Position = new Vec3(0f, 0f, 1f), Grounded = true };
        }

        private void Run(float seconds, bool press = false)
        {
            int ticks = (int)System.Math.Ceiling(seconds / Dt);
            for (int i = 0; i < ticks; i++)
            {
                TrashSystem.Tick(state, player, new TrashInput { PressUse = press && i == 0 }, bag, tuning, Dt);
            }
        }

        [Test]
        public void StartsFullAndAllHidden()
        {
            TrashBin bin = state.Bins[0];
            Assert.AreEqual(3, bin.Grid.Count);
            Assert.AreEqual(3, bin.Hidden.Count);
            Assert.IsTrue(bin.HasLoot);
        }

        [Test]
        public void TapUseOpensTheNearestBin()
        {
            Run(0.1f, press: true);
            Assert.AreEqual(0, state.Open);
        }

        [Test]
        public void FarAwayTheTapDoesNothing()
        {
            player.Position = new Vec3(5f, 0f, 0f);
            Run(0.1f, press: true);
            Assert.AreEqual(-1, state.Open);
        }

        [Test]
        public void RevealsOneThingEvery1_1Seconds()
        {
            Run(0.1f, press: true);
            Run(0.9f);
            Assert.AreEqual(3, state.Bins[0].Hidden.Count);
            Run(0.2f);
            Assert.AreEqual(2, state.Bins[0].Hidden.Count);
            Run(2.3f);
            Assert.AreEqual(0, state.Bins[0].Hidden.Count);
        }

        [Test]
        public void HiddenThingsCannotBeTaken()
        {
            Run(0.1f, press: true);
            TrashBin bin = state.Bins[0];
            GridItem hidden = bin.Hidden[bin.Hidden.Count - 1];
            Assert.IsFalse(TrashSystem.CanTake(state, hidden));
            Run(3.5f);
            Assert.IsTrue(TrashSystem.CanTake(state, hidden));
        }

        [Test]
        public void WalkingAwayClosesAndRevealedStaysRevealed()
        {
            Run(0.1f, press: true);
            Run(1.2f);
            player.Position = new Vec3(10f, 0f, 0f);
            Run(0.1f);
            Assert.AreEqual(-1, state.Open);
            Assert.AreEqual(2, state.Bins[0].Hidden.Count);
        }

        [Test]
        public void CashStaysInTheBinAsAnItemToTake()
        {
            tuning.Loot.Clear();
            tuning.Loot.Add(new TrashLoot { Name = "Efectivo", Kind = TrashLootKind.Cash, MinValue = 300, MaxValue = 300 });
            tuning.MinItems = tuning.MaxItems = 1;
            TrashSystem.Fill(state, state.Bins[0], tuning);
            Run(0.1f, press: true);
            Run(1.2f);
            Assert.AreEqual(0, bag.Cash, "la plata queda en el contenedor como un objeto (sesión 19)");
            GridItem cash = state.Bins[0].Grid.Items[0];
            Assert.IsTrue(cash.Item.IsCash);
            Assert.AreEqual(300, cash.Count);
            Assert.IsTrue(GridInventory.TryQuickMove(state.Bins[0].Grid, cash, bag.Grid));
            Assert.AreEqual(300, bag.Cash);
            Assert.IsTrue(state.Bins[0].Grid.IsEmpty);
        }

        [Test]
        public void RefillsTenMinutesAfterItWasOpened()
        {
            Run(0.1f, press: true);
            Run(3.5f);
            foreach (GridItem item in new System.Collections.Generic.List<GridItem>(state.Bins[0].Grid.Items))
            {
                GridInventory.TryQuickMove(state.Bins[0].Grid, item, bag.Grid);
            }
            player.Position = new Vec3(10f, 0f, 0f);
            Run(0.1f);
            Assert.IsFalse(state.Bins[0].HasLoot);
            state.Time = 599.0;
            Run(0.1f);
            Assert.IsFalse(state.Bins[0].HasLoot);
            Run(1f);
            Assert.IsTrue(state.Bins[0].HasLoot);
            Assert.AreEqual(3, state.Bins[0].Hidden.Count);
        }

        [Test]
        public void TrashStacksUpToFifty()
        {
            var grid = new GridInventory(2, 1);
            var trash = new LootItem("Basura", 10, 2, 1, ItemRarity.Common, 50);
            Assert.AreEqual(50, grid.Add(trash, 70));
            Assert.AreEqual(1, grid.Count);
            Assert.AreEqual(500, grid.TotalValue);
        }

        [Test]
        public void QuickMoveMergesStacks()
        {
            var from = new GridInventory(4, 2);
            var to = new GridInventory(4, 2);
            var trash = new LootItem("Basura", 10, 2, 1, ItemRarity.Common, 50);
            from.Add(trash, 30);
            to.Add(trash, 10);
            Assert.IsTrue(GridInventory.TryQuickMove(from, from.Items[0], to));
            Assert.AreEqual(1, to.Count);
            Assert.AreEqual(40, to.Items[0].Count);
            Assert.IsTrue(from.IsEmpty);
        }

        [Test]
        public void DroppingOnASameStackAddsToIt()
        {
            var grid = new GridInventory(4, 2);
            var trash = new LootItem("Basura", 10, 2, 1, ItemRarity.Common, 50);
            GridItem a = grid.TryPlace(trash, 0, 0, false, 45);
            GridItem b = grid.TryPlace(trash, 0, 1, false, 20);
            Assert.IsTrue(GridInventory.TryMove(grid, b, grid, 0, 0, false));
            Assert.AreEqual(50, a.Count);
            Assert.AreEqual(15, b.Count);
        }

        [Test]
        public void APackageOpensIntoAnotherThingInTheSamePlace()
        {
            var grid = new GridInventory(3, 2);
            GridItem package = grid.TryPlace(new LootItem("Paquete", 0, 1, 1, ItemRarity.Uncommon, 1, true), 2, 1, false);
            GridItem result = TrashSystem.OpenPackage(state, grid, package, tuning);
            Assert.IsNotNull(result);
            Assert.AreEqual("Celular", result.Item.Name);
            Assert.AreEqual(2, result.X);
            Assert.AreEqual(1, result.Y);
            Assert.IsFalse(grid.Contains(package));
        }

        [Test]
        public void FencePaysEachThingInTheStack()
        {
            var fenceTuning = new FenceTuning { PriceRate = 0.5f };
            var trash = new LootItem("Basura", 10, 2, 1, ItemRarity.Common, 50);
            Assert.AreEqual(5, FenceSystem.PriceOf(trash, fenceTuning));
        }
    }
}
