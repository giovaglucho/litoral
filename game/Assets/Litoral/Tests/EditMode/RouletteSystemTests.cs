using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class RouletteSystemTests
    {
        private RouletteTuning tuning;
        private RouletteState table;
        private Backpack bag;

        [SetUp]
        public void SetUp()
        {
            tuning = new RouletteTuning { MaxTotalBet = 10000, StraightPayout = 36, DozenPayout = 3, EvenMoneyPayout = 2, SpinSeconds = 4f, BigWin = 100000 };
            table = new RouletteState();
            bag = new Backpack(5, 3);
            bag.AddCash(20000);
        }

        [Test]
        public void LaRuedaTieneLos37NumerosUnaVez()
        {
            var seen = new bool[37];
            foreach (int n in RouletteSystem.WheelOrder) seen[n] = true;
            Assert.AreEqual(37, RouletteSystem.WheelOrder.Length);
            foreach (bool s in seen) Assert.IsTrue(s);
            int reds = 0;
            for (int n = 0; n <= 36; n++) if (RouletteSystem.IsRed(n)) reds++;
            Assert.AreEqual(18, reds);
            Assert.IsFalse(RouletteSystem.IsRed(0) || RouletteSystem.IsBlack(0));
        }

        [Test]
        public void PlenoYColorPaganAlTerminarDeGirar()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(14), 1000, bag, tuning));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), 5000, bag, tuning));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Spin(table, bag, tuning, 14));
            Assert.AreEqual(14000, bag.Cash);                      // se cobra al tirar
            Assert.IsFalse(RouletteSystem.Tick(table, bag, tuning, 3.9f));
            Assert.AreEqual(14000, bag.Cash);                      // todavía gira
            Assert.IsTrue(RouletteSystem.Tick(table, bag, tuning, 0.2f));
            Assert.AreEqual(36000 + 10000, table.Payout);         // 14 ×36 y rojo ×2
            Assert.AreEqual(14000 + 46000, bag.Cash);
            Assert.IsFalse(RouletteSystem.Tick(table, bag, tuning, 1f)); // paga una sola vez
        }

        [Test]
        public void ElCeroSoloLoGanaElPlenoAlCero()
        {
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), 2000, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Even), 2000, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Dozen1), 2000, bag, tuning);
            RouletteSystem.Place(table, RouletteBet.On(0), 1000, bag, tuning);
            RouletteSystem.Spin(table, bag, tuning, 0);
            RouletteSystem.Tick(table, bag, tuning, 5f);
            Assert.AreEqual(36000, table.Payout);
            Assert.AreEqual(20000 - 7000 + 36000, bag.Cash);
        }

        [Test]
        public void DocenaPaga3YMitadPaga2()
        {
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Dozen3), 1000, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.High), 1000, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Low), 1000, bag, tuning);
            RouletteSystem.Spin(table, bag, tuning, 30);
            RouletteSystem.Tick(table, bag, tuning, 5f);
            Assert.AreEqual(3000 + 2000, table.Payout);
        }

        [Test]
        public void NoSePasaDelTopeNiDelEfectivo()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(7), 9000, bag, tuning));
            Assert.AreEqual(RouletteRefusal.OverLimit, RouletteSystem.Place(table, RouletteBet.On(8), 1500, bag, tuning));
            var poor = new Backpack(5, 3);
            poor.AddCash(800);
            Assert.AreEqual(RouletteRefusal.NoCash, RouletteSystem.Place(new RouletteState(), RouletteBet.On(1), 1000, poor, tuning));
            Assert.AreEqual(RouletteRefusal.NoBets, RouletteSystem.Spin(new RouletteState(), bag, tuning, 3));
        }

        [Test]
        public void LoApostadoQuedaParaRepetirYSePuedeSacar()
        {
            RouletteSystem.Place(table, RouletteBet.On(5), 3000, bag, tuning);
            RouletteSystem.Spin(table, bag, tuning, 6);
            Assert.AreEqual(RouletteRefusal.Spinning, RouletteSystem.Place(table, RouletteBet.On(1), 500, bag, tuning));
            RouletteSystem.Tick(table, bag, tuning, 5f);
            Assert.AreEqual(0, table.Payout);
            Assert.AreEqual(3000, table.Amount(RouletteBet.On(5)));
            Assert.AreEqual(2000, RouletteSystem.Remove(table, RouletteBet.On(5), 2000));
            Assert.AreEqual(1000, table.Total);
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Spin(table, bag, tuning, 5));
            RouletteSystem.Tick(table, bag, tuning, 5f);
            Assert.AreEqual(36000, table.Payout);
        }
    }
}
