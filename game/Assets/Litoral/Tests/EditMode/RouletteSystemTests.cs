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
            tuning = new RouletteTuning { StraightPayout = 36, DozenPayout = 3, EvenMoneyPayout = 2, BettingSeconds = 35f, SpinSeconds = 5f, BigWin = 100000 };
            table = new RouletteState(tuning.BettingSeconds);
            bag = new Backpack(5, 3);
            bag.AddCash(20000);
        }

        /// <summary>Lleva la mesa hasta que paga, con <paramref name="number"/> como número.</summary>
        private void PlayRound(int number)
        {
            Assert.AreEqual(RouletteRound.BetsClosed, RouletteSystem.Tick(table, bag, tuning, table.Countdown, () => number));
            Assert.AreEqual(RouletteRound.Paid, RouletteSystem.Tick(table, bag, tuning, tuning.SpinSeconds, () => number));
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
        public void LaMesaGiraSolaCada40Segundos()
        {
            Assert.AreEqual(RouletteRound.None, RouletteSystem.Tick(table, bag, tuning, 34.9f, () => 3));
            Assert.IsFalse(table.Spinning);
            Assert.AreEqual(RouletteRound.BetsClosed, RouletteSystem.Tick(table, bag, tuning, 0.2f, () => 3));
            Assert.IsTrue(table.Spinning);
            Assert.AreEqual(3, table.Number);
            Assert.AreEqual(RouletteRound.None, RouletteSystem.Tick(table, bag, tuning, 4.7f, () => 9));
            Assert.AreEqual(RouletteRound.Paid, RouletteSystem.Tick(table, bag, tuning, 0.2f, () => 9));
            Assert.IsFalse(table.Spinning);
            Assert.AreEqual(1, table.Round);
            Assert.AreEqual(35f, table.Countdown, 0.01f); // la tirada siguiente, sin perder el resto del tick
        }

        [Test]
        public void LasFichasSalenDelEfectivoAlPonerlasYPaganAlParar()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(14), 1000, bag));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), 5000, bag));
            Assert.AreEqual(14000, bag.Cash);
            RouletteSystem.Tick(table, bag, tuning, table.Countdown, () => 14);
            Assert.AreEqual(14000, bag.Cash); // todavía gira
            RouletteSystem.Tick(table, bag, tuning, tuning.SpinSeconds, () => 14);
            Assert.AreEqual(36000 + 10000, table.Payout); // 14 ×36 y rojo ×2
            Assert.AreEqual(6000, table.Stake);
            Assert.AreEqual(14000 + 46000, bag.Cash);
        }

        [Test]
        public void AlPagarElTableroQuedaLimpio()
        {
            RouletteSystem.Place(table, RouletteBet.On(5), 3000, bag);
            PlayRound(6);
            Assert.AreEqual(0, table.Payout);
            Assert.AreEqual(0, table.Total);
            Assert.AreEqual(0, table.Amount(RouletteBet.On(5)));
            Assert.AreEqual(17000, bag.Cash);
        }

        [Test]
        public void ElCeroSoloLoGanaElPlenoAlCero()
        {
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), 2000, bag);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Even), 2000, bag);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Dozen1), 2000, bag);
            RouletteSystem.Place(table, RouletteBet.On(0), 1000, bag);
            PlayRound(0);
            Assert.AreEqual(36000, table.Payout);
            Assert.AreEqual(20000 - 7000 + 36000, bag.Cash);
        }

        [Test]
        public void DocenaPaga3YMitadPaga2()
        {
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Dozen3), 1000, bag);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.High), 1000, bag);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Low), 1000, bag);
            PlayRound(30);
            Assert.AreEqual(3000 + 2000, table.Payout);
        }

        [Test]
        public void SinTopeHastaElEfectivo()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(7), 15000, bag));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(8), 5000, bag));
            Assert.AreEqual(0, bag.Cash);
            Assert.AreEqual(RouletteRefusal.NoCash, RouletteSystem.Place(table, RouletteBet.On(9), 500, bag));
            Assert.AreEqual(20000, table.Total);
        }

        [Test]
        public void SacarDevuelveLaPlataYConLaRuedaGirandoNoSeToca()
        {
            RouletteSystem.Place(table, RouletteBet.On(5), 3000, bag);
            Assert.AreEqual(2000, RouletteSystem.Remove(table, RouletteBet.On(5), 2000, bag));
            Assert.AreEqual(19000, bag.Cash);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Odd), 4000, bag);
            Assert.AreEqual(5000, RouletteSystem.Clear(table, bag));
            Assert.AreEqual(20000, bag.Cash);
            RouletteSystem.Place(table, RouletteBet.On(1), 1000, bag);
            RouletteSystem.Tick(table, bag, tuning, table.Countdown, () => 2);
            Assert.AreEqual(RouletteRefusal.Closed, RouletteSystem.Place(table, RouletteBet.On(1), 500, bag));
            Assert.AreEqual(0, RouletteSystem.Remove(table, RouletteBet.On(1), 1000, bag));
            Assert.AreEqual(0, RouletteSystem.Clear(table, bag));
            Assert.AreEqual(19000, bag.Cash);
        }
    }
}
