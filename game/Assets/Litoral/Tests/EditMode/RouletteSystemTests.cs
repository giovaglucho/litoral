using Litoral.Simulation.Inventory;
using Litoral.Simulation.Parador;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>La ruleta con fichas (sesión 19, como en el género): se juega solo con fichas de la mochila.</summary>
    public sealed class RouletteSystemTests
    {
        private const int K1 = 0, K5 = 1, K25 = 2, K50 = 3, K100 = 4;
        private RouletteTuning tuning;
        private RouletteState table;
        private Backpack bag;

        [SetUp]
        public void SetUp()
        {
            tuning = new RouletteTuning
            {
                StraightPayout = 36, DozenPayout = 3, EvenMoneyPayout = 2,
                BettingSeconds = 20f, SpinSeconds = 15f, ResultSeconds = 8f, BigWin = 100000, MaxBet = 200000,
                ChipValues = new[] { 1000, 5000, 25000, 50000, 100000 },
                ChipRarities = new[] { ItemRarity.Common, ItemRarity.Uncommon, ItemRarity.Epic, ItemRarity.Legendary, ItemRarity.Exotic },
                ChipStack = 100,
            };
            table = new RouletteState(tuning.BettingSeconds, tuning.ChipCount);
            bag = new Backpack(5, 3);
            bag.AddCash(20000);
        }

        private int Chips(int chip) => bag.Grid.CountOf(tuning.Chip(chip).Name);

        /// <summary>Lleva la mesa hasta que paga, con <paramref name="number"/> como número.</summary>
        private void PlayRound(int number, Backpack into = null)
        {
            Assert.AreEqual(RouletteRound.BetsClosed, RouletteSystem.Tick(table, into ?? bag, tuning, table.Countdown, () => number));
            Assert.AreEqual(RouletteRound.Paid, RouletteSystem.Tick(table, into ?? bag, tuning, tuning.SpinSeconds, () => number));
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
        public void LaTiradaDura43Segundos_20DeApuestas15DeGiroY8DeResultado()
        {
            Assert.AreEqual(RouletteRound.None, RouletteSystem.Tick(table, bag, tuning, 19.9f, () => 3));
            Assert.IsTrue(table.Open);
            Assert.AreEqual(RouletteRound.BetsClosed, RouletteSystem.Tick(table, bag, tuning, 0.2f, () => 3));
            Assert.IsTrue(table.Spinning);
            Assert.AreEqual(3, table.Number);
            Assert.AreEqual(RouletteRound.None, RouletteSystem.Tick(table, bag, tuning, 14.5f, () => 9));
            Assert.AreEqual(RouletteRound.Paid, RouletteSystem.Tick(table, bag, tuning, 0.5f, () => 9));
            Assert.AreEqual(RoulettePhase.Result, table.Phase);
            Assert.AreEqual(1, table.Round);
            Assert.AreEqual(RouletteRound.None, RouletteSystem.Tick(table, bag, tuning, 7.7f, () => 9));
            Assert.AreEqual(RouletteRound.Opened, RouletteSystem.Tick(table, bag, tuning, 0.3f, () => 9));
            Assert.IsTrue(table.Open);
            Assert.AreEqual(20f, table.Countdown, 0.2f); // la tirada siguiente, sin perder el resto del tick
        }

        [Test]
        public void ElCambioEs1a1SinComisionYLasFichasVanALaMochila()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.BuyChips(bag, tuning, K5, 3));
            Assert.AreEqual(5000, bag.Cash);
            Assert.AreEqual(3, Chips(K5));
            Assert.AreEqual(2, bag.Grid.Items.Count, "la plata que quedó y las fichas, una casilla cada una");
            Assert.AreEqual(RouletteRefusal.NoCash, RouletteSystem.BuyChips(bag, tuning, K25, 1));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.SellChips(bag, tuning, K5, 2));
            Assert.AreEqual(15000, bag.Cash);
            Assert.AreEqual(1, Chips(K5));
            Assert.AreEqual(RouletteRefusal.NoChips, RouletteSystem.SellChips(bag, tuning, K5, 2));
            Assert.AreEqual("Ficha de $ 5.000", tuning.Chip(K5).Name);
            Assert.IsTrue(tuning.Chip(K5).IsChip);
        }

        [Test]
        public void ConLaMochilaLlenaElCambioCuentaElLugarQueLiberaLaPlata()
        {
            var full = new Backpack(1, 1);
            full.AddCash(5000);
            Assert.AreEqual(1, RouletteSystem.MaxBuy(full, tuning, K5), "la plata se va y la ficha ocupa su casilla");
            Assert.AreEqual(RouletteRefusal.NoRoom, RouletteSystem.BuyChips(full, tuning, K1, 5 - 1), "quedarían $ 1.000 y no hay dónde");
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.BuyChips(full, tuning, K1, 5));
            Assert.AreEqual(0, full.Cash);
            Assert.AreEqual(5, RouletteSystem.MaxSell(full, tuning, K1));
        }

        [Test]
        public void SoloSeApuestaConFichasYGanarPagaEnFichas()
        {
            Assert.AreEqual(RouletteRefusal.NoChips, RouletteSystem.Place(table, RouletteBet.On(14), K1, bag, tuning), "con efectivo no se juega");
            RouletteSystem.BuyChips(bag, tuning, K1, 2);
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(14), K1, bag, tuning));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Black), K1, bag, tuning));
            Assert.AreEqual(0, Chips(K1), "las fichas salen de la mochila al ponerlas");
            Assert.AreEqual(2000, table.Total);
            PlayRound(14);
            Assert.AreEqual(36000, table.Payout, "pleno ×36; el negro perdió");
            Assert.AreEqual(18000, bag.Cash, "el efectivo no cambia");
            Assert.AreEqual(1, Chips(K25));
            Assert.AreEqual(2, Chips(K5));
            Assert.AreEqual(1, Chips(K1), "de las grandes a las chicas: 25.000 + 2 × 5.000 + 1.000");
        }

        [Test]
        public void DespuesDelResultadoElTableroQuedaLimpio()
        {
            RouletteSystem.BuyChips(bag, tuning, K5, 1);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), K5, bag, tuning);
            PlayRound(1);
            Assert.AreEqual(5000, table.Total, "mientras se ve el resultado las fichas siguen en la mesa");
            Assert.AreEqual(RouletteRefusal.Closed, RouletteSystem.Place(table, RouletteBet.On(3), K5, bag, tuning));
            Assert.AreEqual(RouletteRound.Opened, RouletteSystem.Tick(table, bag, tuning, tuning.ResultSeconds, () => 0));
            Assert.AreEqual(0, table.Total);
            Assert.AreEqual(2, Chips(K5));
        }

        [Test]
        public void ElCeroSoloLoGanaElPlenoAlCero()
        {
            RouletteSystem.BuyChips(bag, tuning, K1, 3);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Red), K1, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Even), K1, bag, tuning);
            RouletteSystem.Place(table, RouletteBet.On(0), K1, bag, tuning);
            PlayRound(0);
            Assert.AreEqual(36000, table.Payout);
        }

        [Test]
        public void DocenaPaga3YMitadPaga2()
        {
            RouletteSystem.BuyChips(bag, tuning, K1, 2);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.Dozen2), K1, bag, tuning);
            RouletteSystem.Place(table, new RouletteBet(RouletteBetKind.High), K1, bag, tuning);
            PlayRound(20);
            Assert.AreEqual(5000, table.Payout);
        }

        [Test]
        public void TopeDe200000PorLugarDelTablero()
        {
            var rich = new Backpack(7, 5);
            rich.Grid.Add(tuning.Chip(K100), 3);
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(7), K100, rich, tuning));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(7), K100, rich, tuning));
            Assert.AreEqual(RouletteRefusal.OverLimit, RouletteSystem.Place(table, RouletteBet.On(7), K100, rich, tuning));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Place(table, RouletteBet.On(8), K100, rich, tuning), "en otro lugar, sí");
        }

        [Test]
        public void SacarDevuelveLaUltimaFichaYConLaRuedaGirandoNoSeToca()
        {
            RouletteSystem.BuyChips(bag, tuning, K1, 1);
            RouletteSystem.BuyChips(bag, tuning, K5, 1);
            RouletteSystem.Place(table, RouletteBet.On(7), K1, bag, tuning);
            RouletteSystem.Place(table, RouletteBet.On(7), K5, bag, tuning);
            Assert.AreEqual(K5, table.TopChip(RouletteBet.On(7)));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Remove(table, RouletteBet.On(7), bag, tuning));
            Assert.AreEqual(1, Chips(K5));
            Assert.AreEqual(1000, table.Amount(RouletteBet.On(7)));
            RouletteSystem.Place(table, RouletteBet.On(9), K5, bag, tuning);
            Assert.AreEqual(RouletteRound.BetsClosed, RouletteSystem.Tick(table, bag, tuning, tuning.BettingSeconds, () => 1));
            Assert.AreEqual(RouletteRefusal.Closed, RouletteSystem.Remove(table, RouletteBet.On(7), bag, tuning));
            Assert.AreEqual(0, RouletteSystem.Clear(table, bag, tuning));
            Assert.AreEqual(6000, table.Total);
        }

        [Test]
        public void SacarTodoDevuelveLasFichas()
        {
            RouletteSystem.BuyChips(bag, tuning, K1, 3);
            RouletteSystem.Place(table, RouletteBet.On(1), K1, bag, tuning);
            RouletteSystem.Place(table, RouletteBet.On(2), K1, bag, tuning);
            Assert.AreEqual(2000, RouletteSystem.Clear(table, bag, tuning));
            Assert.AreEqual(3, Chips(K1));
            Assert.AreEqual(0, table.Total);
        }

        [Test]
        public void SiElPremioNoEntraQuedaEnLaMesaHastaRetirarlo()
        {
            var small = new Backpack(1, 1);
            small.Grid.Add(tuning.Chip(K1), 2);
            RouletteSystem.Place(table, RouletteBet.On(5), K1, small, tuning);
            PlayRound(5, small);
            Assert.AreEqual(36000, table.Payout);
            Assert.AreEqual(2, small.Grid.CountOf(tuning.Chip(K1).Name), "la de $ 1.000 se suma a su pila");
            Assert.AreEqual(35000, RouletteSystem.PendingValue(table, tuning), "la de 25.000 y las dos de 5.000 no entran");
            small.Grid.TakeAmount(tuning.Chip(K1).Name, 2); // hace lugar
            Assert.AreEqual(25000, RouletteSystem.Collect(table, small, tuning));
            Assert.AreEqual(10000, RouletteSystem.PendingValue(table, tuning));
        }

        [Test]
        public void LaVentanaDeCambioCambiaVariasFichasJuntasTodoONada()
        {
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Exchange(bag, tuning, new[] { 5, 3, 0, 0, 0 }, true));
            Assert.AreEqual(0, bag.Cash);
            Assert.AreEqual(5, Chips(K1));
            Assert.AreEqual(3, Chips(K5));
            Assert.AreEqual(RouletteRefusal.NoChips, RouletteSystem.Exchange(bag, tuning, new[] { 6, 0, 0, 0, 0 }, false));
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Exchange(bag, tuning, new[] { 5, 1, 0, 0, 0 }, false, apply: false));
            Assert.AreEqual(5, Chips(K1), "con apply: false solo prueba");
            Assert.AreEqual(RouletteRefusal.None, RouletteSystem.Exchange(bag, tuning, new[] { 5, 1, 0, 0, 0 }, false));
            Assert.AreEqual(10000, bag.Cash);
            Assert.AreEqual(2, Chips(K5));
        }
    }
}
