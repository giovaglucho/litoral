using System;
using System.Collections.Generic;
using Litoral.Simulation.Economy;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class EconomyModelTests
    {
        [Test]
        public void Heist_CashPlusLabelPrice_TimesFame()
        {
            var register = new LootContents { Cash = 1000 };
            var showcase = new LootContents();
            showcase.Items.Add(new LootItem("Celular", 400));
            var fixtures = new List<LootContents> { register, showcase };
            var fence = new FenceTuning { PriceRate = 1f };
            Assert.AreEqual(1400, EconomyModel.HeistValue(fixtures, null, 0f, fence, 1f, new Random(1)));
            Assert.AreEqual(1540, EconomyModel.HeistValue(fixtures, null, 0f, fence, 1.35f, new Random(1)),
                "la fama sube lo que paga el reducidor, no el efectivo");
        }

        [Test]
        public void Heist_ExtraLoot_AlwaysWithChanceOne()
        {
            var fixtures = new List<LootContents> { new LootContents(), new LootContents() };
            var bonus = new List<LootItem> { new LootItem("Tablet", 1600) };
            var fence = new FenceTuning { PriceRate = 1f };
            Assert.AreEqual(3200, EconomyModel.HeistValue(fixtures, bonus, 1f, fence, 1f, new Random(1)));
        }

        [Test]
        public void Bin_CashOnly_IsTheCash()
        {
            var trash = new TrashTuning
            {
                GridWidth = 5,
                GridHeight = 3,
                MinItems = 1,
                MaxItems = 1,
            };
            trash.Loot.Add(new TrashLoot { Name = "Efectivo", Kind = TrashLootKind.Cash, Weight = 1f, MinValue = 200, MaxValue = 200 });
            var fence = new FenceTuning { PriceRate = 1f };
            Assert.AreEqual(200, EconomyModel.BinValue(trash, fence, 1f, 9));
        }

        [Test]
        public void Summary_PercentilesAndMean()
        {
            var samples = new List<int>();
            for (int i = 1; i <= 101; i++) samples.Add(i);
            EconomySummary s = EconomyModel.Summarize(samples);
            Assert.AreEqual(51f, s.Mean, 0.001f);
            Assert.AreEqual(51, s.Median);
            Assert.AreEqual(11, s.P10);
            Assert.AreEqual(91, s.P90);
            Assert.AreEqual(101, s.Max);
        }
    }
}
