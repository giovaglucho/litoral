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
                OpeningCost = 5000,
                ConfirmSeconds = 6f,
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

        /// <summary>Un toque de la tecla de la ventanilla (un tick apretada).</summary>
        private bool Press(BankEvent? watch = null) => Run(Dt, new BankInput { PressCounter = true }, watch);

        private void Wait(float seconds) => Run(seconds, new BankInput());

        private void Release() => Run(Dt, new BankInput());

        private void OpenAccount()
        {
            Assert.IsTrue(Press(BankEvent.ConfirmAsked));
            Wait(0.5f);
            Assert.IsTrue(Press(BankEvent.AccountOpened));
        }

        [Test]
        public void ElPrimerToquePreguntaSiEstasSeguroYNoCobra()
        {
            Assert.IsTrue(Press(BankEvent.ConfirmAsked));
            Assert.IsTrue(state.AwaitingConfirm);
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void ConfirmarAbreLaCuentaEnCeroYElCostoSeGasta()
        {
            OpenAccount();
            Assert.IsTrue(state.Account.IsOpen);
            Assert.AreEqual(0, state.Account.Balance);
            Assert.AreEqual(10000, bag.Cash);
            Assert.IsFalse(state.AwaitingConfirm);
        }

        [Test]
        public void NoHaceFaltaMantenerLaTecla()
        {
            Press();
            Wait(3f);
            Assert.IsTrue(state.AwaitingConfirm);
            Assert.IsFalse(state.Account.IsOpen);
        }

        [Test]
        public void SiNoConfirmaATiempoSeCancelaSinCobrar()
        {
            Press();
            Assert.IsTrue(Run(tuning.ConfirmSeconds + 0.2f, new BankInput(), BankEvent.ConfirmCancelled));
            Assert.IsFalse(state.AwaitingConfirm);
            Assert.IsFalse(Press(BankEvent.AccountOpened));
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void IrseDeLaVentanillaCancelaLaPregunta()
        {
            Press();
            player.Position = new Vec3(0f, 0f, 5f);
            Assert.IsTrue(Run(Dt, new BankInput(), BankEvent.ConfirmCancelled));
            player.Position = new Vec3(0f, 0f, 1f);
            Assert.IsFalse(Press(BankEvent.AccountOpened));
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void PonerseElPasamontanasCancelaLaPregunta()
        {
            Press();
            neighbor = false;
            Assert.IsTrue(Run(Dt, new BankInput(), BankEvent.ConfirmCancelled));
            Assert.IsFalse(state.Account.IsOpen);
        }

        [Test]
        public void ElLadronNoPuedeAbrirLaCuenta()
        {
            neighbor = false;
            Assert.IsTrue(Press(BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotNeighbor, state.Refusal);
            Assert.IsFalse(state.AwaitingConfirm);
            Assert.AreEqual(15000, bag.Cash);
        }

        [Test]
        public void AlLadronConCuentaLeDicenQueSoloAtiendenVecinos()
        {
            OpenAccount();
            neighbor = false;
            Assert.IsTrue(Press(BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotNeighbor, state.Refusal);
        }

        [Test]
        public void SinElCostoEnEfectivoNoSeAbre()
        {
            bag.TakeCash(11000);
            Assert.IsTrue(Press(BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NotEnoughCash, state.Refusal);
            Assert.IsFalse(state.Account.IsOpen);
            Assert.AreEqual(4000, bag.Cash);
        }

        [Test]
        public void LejosDeLaVentanillaNoPasaNada()
        {
            player.Position = new Vec3(0f, 0f, 5f);
            Assert.IsFalse(Press(BankEvent.ConfirmAsked));
            Assert.IsFalse(state.NearCounter);
            Assert.IsFalse(state.AwaitingConfirm);
        }

        [Test]
        public void NoSeAbreDosVeces()
        {
            OpenAccount();
            Wait(0.5f);
            Assert.IsTrue(Press(BankEvent.Refused));
            Assert.AreEqual(BankRefusal.AlreadyOpen, state.Refusal);
            Assert.AreEqual(10000, bag.Cash);
        }

        [Test]
        public void SoloElLavadoCargaLaCuenta()
        {
            Assert.IsFalse(BankSystem.Launder(state, 8000), "sin cuenta no se lava");
            OpenAccount();
            Assert.AreEqual(0, state.Account.Balance);
            Assert.IsTrue(BankSystem.Launder(state, 8000));
            Assert.AreEqual(8000, state.Account.Balance);
            Assert.AreEqual(10000, bag.Cash, "lavar no toca el efectivo que lleva encima");
        }

        [Test]
        public void ConLaCuentaRecienAbiertaElCajeroDiceQueEstaEnCero()
        {
            OpenAccount();
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Assert.IsTrue(Run(Dt * 2, new BankInput { HoldWithdraw = true }, BankEvent.Refused));
            Assert.AreEqual(BankRefusal.NoBalance, state.Refusal);
            Assert.AreEqual(10000, bag.Cash);
        }

        [Test]
        public void ElCajeroDaEfectivoDeLaCuenta()
        {
            OpenAccount();
            BankSystem.Launder(state, 10000);
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Assert.IsTrue(Run(tuning.WithdrawSeconds + 0.2f, new BankInput { HoldWithdraw = true }, BankEvent.Withdrawn));
            Assert.AreEqual(4000, state.LastWithdrawn);
            Assert.AreEqual(6000, state.Account.Balance);
            Assert.AreEqual(14000, bag.Cash);
        }

        [Test]
        public void ElCajeroDaLoQueQuedaYDespuesSeNiega()
        {
            OpenAccount();
            BankSystem.Launder(state, 10000);
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            for (int i = 0; i < 3; i++)
            {
                Run(tuning.WithdrawSeconds + 0.2f, new BankInput { HoldWithdraw = true });
                Release();
            }
            Assert.AreEqual(0, state.Account.Balance);
            Assert.AreEqual(20000, bag.Cash);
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
            BankSystem.Launder(state, 10000);
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Run(tuning.WithdrawSeconds * 3f, new BankInput { HoldWithdraw = true });
            Assert.AreEqual(6000, state.Account.Balance);
        }

        [Test]
        public void MoverseCancelaLaExtraccion()
        {
            OpenAccount();
            BankSystem.Launder(state, 10000);
            player.Position = Atm + new Vec3(0f, 0f, 1f);
            Run(1f, new BankInput { HoldWithdraw = true });
            player.Velocity = new Vec3(2f, 0f, 0f);
            Assert.IsTrue(Run(Dt, new BankInput { HoldWithdraw = true }, BankEvent.WithdrawCancelled));
            Assert.AreEqual(10000, state.Account.Balance);
        }

        [Test]
        public void LaCuentaNoSePierdeSiSeVaciaLaMochila()
        {
            OpenAccount();
            BankSystem.Launder(state, 7000);
            bag.Clear();
            Assert.IsTrue(state.Account.IsOpen);
            Assert.AreEqual(7000, state.Account.Balance);
        }
    }
}
