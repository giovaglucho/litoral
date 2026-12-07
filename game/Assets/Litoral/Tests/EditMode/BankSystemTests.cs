using Litoral.Simulation.Banking;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class BankSystemTests
    {
        private const float Dt = 1f / 30f;
        private static readonly Vec3 Counter = new Vec3(0f, 0f, 0f);
        private static readonly Vec3 Atm = new Vec3(20f, 0f, 0f);

        private BankTuning tuning;
        private BankState state;
        private Backpack bag;
        private CharacterState player;
        private bool neighbor;

        [SetUp]
        public void SetUp()
        {
            tuning = new BankTuning
            {
                InteractDistance = 1.5f,
                CancelSpeed = 0.5f,
                OpeningMinimum = 10000,
                OpenSeconds = 3f,
                WithdrawAmount = 4000,
                WithdrawSeconds = 2f,
            };
            state = new BankState();
            bag = new Backpack(5, 3);
            bag.AddCash(15000);
            player = new CharacterState { Position = new Vec3(0f, 0f, 1f), Grounded = true };
            neighbor = true;
        }

        private bool Run(float seconds, BankInput input, BankEvent? watch = null)
        {
            bool seen = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                BankSystem.Tick(state, player, neighbor, input, bag, tuning, Counter, Atm, Dt);
                if (watch.HasValue && state.Events.Contains(watch.Value)) seen = true;
            }
            return seen;
        }

        private void Release() => Run(Dt, new BankInput());

        private void OpenAccount()
        {
            Assert.IsTrue(Run(tuning.OpenSeconds + 0.2f, new BankInput { HoldOpen = true }, BankEvent.AccountOpened));
            Release();
        }

        [Test]
        public void VecinoConElMinimoAbreLaCuentaYElMinimoPasaALaCuenta()
        {
            OpenAccount();
            Assert.IsTrue(state.Account.IsOpen);
            Assert.AreEqual(10000, state.Account.Balance);
            Assert.AreEqual(5000, bag.Cash);
        }

        [Test]
        public void ElTramiteLlevaSuTiempo()
        {
            Assert.IsFalse(Run(tuning.OpenSeconds - 0.3f, new BankInput { HoldOpen = true }, BankEvent.AccountOpened));
            Assert.IsNotNull(state.Opening);
            Assert.IsFalse(state.Account.IsOpen);
        }

        [Test]
        public void SoltarLaTeclaCancelaElTramiteYNoCobra()
        {
            Run(1f, new BankInput { HoldOpen = true });
            Assert.IsTrue(Run(Dt, new BankInput(), BankEvent.OpenCancelled));
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void MoverseCancelaElTramite()
        {
            Run(1f, new BankInput { HoldOpen = true });
            player.Velocity = new Vec3(2f, 0f, 0f);
            Assert.IsTrue(Run(Dt, new BankInput { HoldOpen = true }, BankEvent.OpenCancelled));
            Assert.IsFalse(state.Account.IsOpen);
        }

        [Test]
        public void ElLadronNoPuedeAbrirLaCuenta()
        {
            neighbor = false;
            Assert.IsTrue(Run(tuning.OpenSeconds + 0.2f, new BankInput { HoldOpen = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotNeighbor, state.Refusal);
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void AlLadronConCuentaLeDicenQueSoloAtiendenVecinos()
        {
            OpenAccount();
            neighbor = false;
            Assert.IsTrue(Run(Dt * 2, new BankInput { HoldOpen = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotNeighbor, state.Refusal);
        }

        [Test]
        public void SinElMinimoNoSeAbre()
        {
            bag.TakeCash(6000);
            Assert.IsTrue(Run(tuning.OpenSeconds + 0.2f, new BankInput { HoldOpen = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotEnoughCash, state.Refusal);
            Assert.IsFalse(state.Account.IsOpen);
        }

        [Test]
        public void LejosDeLaVentanillaNoPasaNada()
        {
            player.Position = new Vec3(0f, 0f, 5f);
            Run(tuning.OpenSeconds + 0.2f, new BankInput { HoldOpen = true });
            Assert.IsFalse(state.NearCounter);
            Assert.IsFalse(state.Account.IsOpen);
            Assert.IsNull(state.Opening);
        }

        [Test]
        public void NoSeAbreDosVeces()
        {
            OpenAccount();
            Assert.IsTrue(Run(tuning.OpenSeconds + 0.2f, new BankInput { HoldOpen = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.AlreadyOpen, state.Refusal);
            Assert.AreEqual(10000, state.Account.Balance);
            Assert.AreEqual(5000, bag.Cash);
        }

        [Test]
        public void ElCajeroDaEfectivoDeLaCuenta()
        {
            OpenAccount();
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Assert.IsTrue(Run(tuning.WithdrawSeconds + 0.2f, new BankInput { HoldWithdraw = true }, BankEvent.Withdrawn));
            Assert.AreEqual(4000, state.LastWithdrawn);
            Assert.AreEqual(6000, state.Account.Balance);
            Assert.AreEqual(9000, bag.Cash);
        }

        [Test]
        public void ElCajeroDaLoQueQuedaYDespuesSeNiega()
        {
            OpenAccount();
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            for (int i = 0; i < 3; i++)
            {
                Run(tuning.WithdrawSeconds + 0.2f, new BankInput { HoldWithdraw = true });
                Release();
            }
            Assert.AreEqual(0, state.Account.Balance);
            Assert.AreEqual(15000, bag.Cash);
            Assert.IsTrue(Run(Dt * 2, new BankInput { HoldWithdraw = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NoBalance, state.Refusal);
        }

        [Test]
        public void SinCuentaElCajeroNoDaNada()
        {
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Assert.IsTrue(Run(tuning.WithdrawSeconds + 0.2f, new BankInput { HoldWithdraw = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NoAccount, state.Refusal);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void HayQueSoltarLaTeclaEntreExtracciones()
        {
            OpenAccount();
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Run(tuning.WithdrawSeconds * 3f, new BankInput { HoldWithdraw = true });
            Assert.AreEqual(6000, state.Account.Balance);
        }

        [Test]
        public void LaCuentaNoSePierdeSiSeVaciaLaMochila()
        {
            OpenAccount();
            bag.Clear();
            Assert.IsTrue(state.Account.IsOpen);
            Assert.AreEqual(10000, state.Account.Balance);
        }
    }
}
