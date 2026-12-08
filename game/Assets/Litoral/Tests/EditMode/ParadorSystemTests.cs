using Litoral.Simulation.Banking;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class ParadorSystemTests
    {
        private ParadorTuning tuning;
        private BankState bank;
        private Backpack bag;

        [SetUp]
        public void SetUp()
        {
            tuning = new ParadorTuning { LaunderCommission = 0.25f, StashCapacity = 150000, TravelSeconds = 2f, InteractDistance = 1.6f };
            bank = new BankState();
            bag = new Backpack(5, 3);
            bag.AddCash(20000);
        }

        [Test]
        public void LavarSinCuentaNoSePuede()
        {
            int net = ParadorSystem.Launder(bank, bag, 10000, tuning, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.NoAccount, refusal);
            Assert.AreEqual(0, net);
            Assert.AreEqual(20000, bag.Cash);
        }

        [Test]
        public void LavarDescuentaLaComisionYMandaElRestoALaCuenta()
        {
            bank.Account.Open();
            int net = ParadorSystem.Launder(bank, bag, 10000, tuning, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.None, refusal);
            Assert.AreEqual(7500, net);
            Assert.AreEqual(10000, bag.Cash);
            Assert.AreEqual(7500, bank.Account.Balance);
        }

        [Test]
        public void LavarMasDeLoQueSeTieneNoSePuede()
        {
            bank.Account.Open();
            ParadorSystem.Launder(bank, bag, 30000, tuning, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.InvalidAmount, refusal);
            Assert.AreEqual(20000, bag.Cash);
            bag.TakeCash(20000);
            ParadorSystem.Launder(bank, bag, 1000, tuning, out refusal);
            Assert.AreEqual(ParadorRefusal.NoCash, refusal);
        }

        [Test]
        public void LaComisionSeRedondeaAlPeso()
        {
            Assert.AreEqual(25, ParadorSystem.Commission(99, tuning));
            Assert.AreEqual(0, ParadorSystem.Commission(0, tuning));
        }

        [Test]
        public void ElEsconditeGuardaHastaElTope()
        {
            var stash = new CashStash(15000);
            int moved = ParadorSystem.Deposit(stash, bag, 20000, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.None, refusal);
            Assert.AreEqual(15000, moved);
            Assert.AreEqual(15000, stash.Amount);
            Assert.AreEqual(5000, bag.Cash);
            ParadorSystem.Deposit(stash, bag, 1000, out refusal);
            Assert.AreEqual(ParadorRefusal.StashFull, refusal);
        }

        [Test]
        public void ElEsconditeDevuelveLoQueHay()
        {
            var stash = new CashStash(tuning.StashCapacity);
            ParadorSystem.Deposit(stash, bag, 8000, out _);
            int moved = ParadorSystem.Withdraw(stash, bag, 10000, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.None, refusal);
            Assert.AreEqual(8000, moved);
            Assert.AreEqual(20000, bag.Cash);
            ParadorSystem.Withdraw(stash, bag, 10000, out refusal);
            Assert.AreEqual(ParadorRefusal.StashEmpty, refusal);
        }

        [Test]
        public void GuardarSinEfectivoNoSePuede()
        {
            var stash = new CashStash(tuning.StashCapacity);
            bag.TakeCash(20000);
            ParadorSystem.Deposit(stash, bag, 1000, out ParadorRefusal refusal);
            Assert.AreEqual(ParadorRefusal.NoCash, refusal);
        }
    }
}
