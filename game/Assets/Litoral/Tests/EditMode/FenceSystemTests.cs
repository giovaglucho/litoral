using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    public sealed class FenceSystemTests
    {
        private const float Dt = 1f / 30f;

        private FenceTuning tuning;
        private List<FenceSpot> spots;
        private FenceState state;
        private Backpack bag;
        private CharacterState player;
        private bool canSell;

        [SetUp]
        public void SetUp()
        {
            tuning = new FenceTuning
            {
                InteractDistance = 1.5f,
                CancelSpeed = 0.5f,
                CollectSeconds = 2f,
                RelocateSeconds = 10f,
                RelocateMinDistance = 30f,
                PriceRate = 0.5f,
                OfferWidth = 6,
                OfferHeight = 4,
            };
            spots = new List<FenceSpot>
            {
                new FenceSpot { Name = "A", Table = new Vec3(0f, 0f, 0f) },
                new FenceSpot { Name = "B", Table = new Vec3(100f, 0f, 0f) },
            };
            state = new FenceState(tuning);
            bag = new Backpack(5, 3);
            player = new CharacterState { Position = new Vec3(0f, 0f, 1f), Grounded = true };
            canSell = true;
        }

        private bool Run(float seconds, FenceInput input, FenceEvent? watch = null)
        {
            bool seen = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                FenceSystem.Tick(state, player, canSell, input, bag, tuning, spots, Dt);
                if (watch.HasValue && state.Events.Contains(watch.Value)) seen = true;
                input.OpenTrade = false;
            }
            return seen;
        }

        private void OfferAll()
        {
            Run(Dt, new FenceInput { OpenTrade = true });
            Assert.IsTrue(state.Trading);
            GridInventory.MoveAll(bag.Grid, state.Offer);
        }

        [Test]
        public void Neighbor_CannotSell()
        {
            canSell = false;
            Run(Dt, new FenceInput { OpenTrade = true });
            Assert.IsFalse(state.Trading);
        }

        [Test]
        public void Sell_PaysOnTheTable_ThenCollectingTakesTime()
        {
            bag.Grid.TryAutoPlace(new LootItem("Reloj", 34000));
            bag.Grid.TryAutoPlace(new LootItem("Celular", 26000, 1, 2));
            OfferAll();
            Assert.AreEqual(30000, FenceSystem.OfferValue(state, tuning));
            Assert.AreEqual(30000, FenceSystem.Sell(state, tuning));
            Assert.IsTrue(bag.Grid.IsEmpty);
            Assert.AreEqual(0, bag.Cash, "la plata queda sobre la mesa");
            Assert.AreEqual(30000, state.TableCash);

            FenceSystem.CloseTrade(state, bag);
            Run(1f, new FenceInput { HoldCollect = true });
            Assert.AreEqual(0, bag.Cash, "todavía la está juntando");
            bool collected = Run(1.1f, new FenceInput { HoldCollect = true }, FenceEvent.Collected);
            Assert.IsTrue(collected);
            Assert.AreEqual(30000, bag.Cash);
            Assert.AreEqual(0, state.TableCash);
        }

        [Test]
        public void Collect_IsCancelledByMovingOrLetting()
        {
            state.TableCash = 5000;
            Run(1f, new FenceInput { HoldCollect = true });
            player.Velocity = new Vec3(3f, 0f, 0f);
            bool cancelled = Run(Dt, new FenceInput { HoldCollect = true }, FenceEvent.CollectCancelled);
            Assert.IsTrue(cancelled);
            player.Velocity = Vec3.Zero;
            Run(0.5f, default);
            Run(1.5f, new FenceInput { HoldCollect = true });
            Assert.AreEqual(0, bag.Cash, "empieza de cero");
            Run(0.6f, new FenceInput { HoldCollect = true });
            Assert.AreEqual(5000, bag.Cash);
        }

        [Test]
        public void ClosingTheWindow_ReturnsWhatWasNotSold()
        {
            bag.Grid.TryAutoPlace(new LootItem("Reloj", 34000));
            OfferAll();
            Assert.IsTrue(bag.Grid.IsEmpty);
            player.Position = new Vec3(5f, 0f, 0f);
            bool closed = Run(Dt, default, FenceEvent.TradeClosed);
            Assert.IsTrue(closed, "alejarse cierra la ventana");
            Assert.AreEqual(1, bag.Grid.Count);
            Assert.IsTrue(state.Offer.IsEmpty);
        }

        [Test]
        public void Van_MovesOnlyWhenThePlayerIsFar_AndTheTableIsEmpty()
        {
            Run(11f, default);
            Assert.AreEqual(0, state.Spot, "el jugador está al lado: no se muda en la cara");
            state.TableCash = 100;
            player.Position = new Vec3(-50f, 0f, 0f);
            Run(1f, default);
            Assert.AreEqual(0, state.Spot, "con plata sobre la mesa espera");
            state.TableCash = 0;
            bool moved = Run(Dt, default, FenceEvent.Relocated);
            Assert.IsTrue(moved);
            Assert.AreEqual(1, state.Spot);
            Assert.AreEqual(tuning.RelocateSeconds, state.RelocateTimer, 0.001f);
        }

        [Test]
        public void MoreFame_PaysMore()
        {
            bag.Grid.TryAutoPlace(new LootItem("Reloj", 34000));
            OfferAll();
            Assert.AreEqual(17000, FenceSystem.OfferValue(state, tuning));
            state.PriceFactor = 1.2f;
            Assert.AreEqual(20400, FenceSystem.OfferValue(state, tuning));
        }
    }
}
