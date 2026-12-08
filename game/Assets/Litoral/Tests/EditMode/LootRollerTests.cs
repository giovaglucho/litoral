using System;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class LootRollerTests
    {
        [Test]
        public void FixedCash_AndFixedItems_ComeOutAsIs()
        {
            var spec = new LootContents { Cash = 500 };
            spec.Items.Add(new LootItem("Celular", 450, 1, 2));
            LootContents loot = LootRoller.Roll(spec, new Random(1));
            Assert.AreEqual(500, loot.Cash);
            Assert.AreEqual(1, loot.Items.Count);
            Assert.AreEqual(950, loot.TotalValue);
        }

        [Test]
        public void CashRange_StaysBetweenMinAndMax()
        {
            var spec = new LootContents { Cash = 400, CashMax = 1200 };
            var random = new Random(7);
            int min = int.MaxValue, max = 0;
            for (int i = 0; i < 2000; i++)
            {
                int cash = LootRoller.Roll(spec, random).Cash;
                min = Math.Min(min, cash);
                max = Math.Max(max, cash);
            }
            Assert.GreaterOrEqual(min, 400);
            Assert.LessOrEqual(max, 1200);
            Assert.Less(min, 500, "debería salir cerca del mínimo alguna vez");
            Assert.Greater(max, 1100, "debería salir cerca del máximo alguna vez");
        }

        [Test]
        public void Table_DrawsItemsCashOrNothing_ByWeight()
        {
            var spec = new LootContents { Draws = 1 };
            spec.Table.Add(new LootDraw { Weight = 90f });
            spec.Table.Add(new LootDraw { Weight = 10f, Item = new LootItem("Lingote", 60000) });
            var random = new Random(3);
            int nothing = 0, ingots = 0;
            for (int i = 0; i < 10000; i++)
            {
                LootContents loot = LootRoller.Roll(spec, random);
                if (loot.Items.Count == 0 && loot.Cash == 0) nothing++;
                else if (loot.Items.Count == 1) ingots++;
            }
            Assert.AreEqual(10000, nothing + ingots);
            Assert.AreEqual(0.10, ingots / 10000.0, 0.015, "el raro sale según su peso");
        }

        [Test]
        public void Table_CashRow_AddsToTheCash_AndDrawsRepeat()
        {
            var spec = new LootContents { Cash = 200, Draws = 2 };
            spec.Table.Add(new LootDraw { Weight = 1f, CashMin = 1000, CashMax = 1000 });
            LootContents loot = LootRoller.Roll(spec, new Random(5));
            Assert.AreEqual(2200, loot.Cash);
            Assert.AreEqual(0, loot.Items.Count);
        }

        [Test]
        public void SameSeed_SameLoot()
        {
            var spec = new LootContents { Cash = 100, CashMax = 900, Draws = 3 };
            spec.Table.Add(new LootDraw { Weight = 1f, CashMin = 10, CashMax = 5000 });
            spec.Table.Add(new LootDraw { Weight = 1f, Item = new LootItem("Reloj", 600) });
            LootContents a = LootRoller.Roll(spec, new Random(42));
            LootContents b = LootRoller.Roll(spec, new Random(42));
            Assert.AreEqual(a.TotalValue, b.TotalValue);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
        }

        [Test]
        public void Rolling_DoesNotChangeTheSpec()
        {
            var spec = new LootContents { Cash = 100, Draws = 2 };
            spec.Table.Add(new LootDraw { Weight = 1f, Item = new LootItem("Reloj", 600) });
            LootRoller.Roll(spec, new Random(1));
            Assert.AreEqual(0, spec.Items.Count);
            Assert.AreEqual(100, spec.Cash);
        }
    }
}
