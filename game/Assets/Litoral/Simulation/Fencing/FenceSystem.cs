using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Fencing
{
    /// <summary>
    /// El reducidor (GDD §10): compra botín común desde una camioneta que cambia de lugar.
    /// - Se le ofrecen objetos de la mochila en su grilla; paga una parte del valor.
    /// - Paga en efectivo sobre la mesa: hay que juntarlo manteniendo una tecla (unos segundos de exposición).
    /// - Cada tanto se muda a otro lugar, nunca en la cara del jugador ni con plata sobre la mesa.
    /// - Con más fama paga más (<see cref="FenceState.PriceFactor"/>).
    /// Vender: solo el ladrón (en la Ciudad) o cualquiera en el Cordón.
    /// </summary>
    public static class FenceSystem
    {
        public static void Tick(FenceState state, CharacterState player, bool canSell, in FenceInput input, Backpack bag,
            FenceTuning tuning, IReadOnlyList<FenceSpot> spots, float deltaTime)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            state.Events.Clear();
            if (spots == null || spots.Count == 0) return;

            float distance = (player.Position - spots[state.Spot].Table).HorizontalLength;
            state.Near = distance <= tuning.InteractDistance;

            if (state.Trading && (!state.Near || !canSell)) CloseTrade(state, bag);
            if (!state.Trading && state.Near && canSell && input.OpenTrade)
            {
                state.Trading = true;
                state.Events.Add(FenceEvent.TradeOpened);
            }

            UpdateCollect(state, player, input, bag, tuning, deltaTime);
            UpdateRelocation(state, distance, tuning, spots, deltaTime);
        }

        private static void UpdateCollect(FenceState state, CharacterState player, in FenceInput input, Backpack bag,
            FenceTuning tuning, float deltaTime)
        {
            if (!input.HoldCollect) state.WaitRelease = false;
            bool can = state.TableCash > 0 && state.Near && !state.Trading
                && player.HorizontalSpeed <= tuning.CancelSpeed;

            if (state.Collect == null)
            {
                if (!input.HoldCollect || !can || state.WaitRelease) return;
                if (bag.CashRoom <= 0)
                {
                    state.WaitRelease = true;
                    state.Events.Add(FenceEvent.NoRoom);
                    return;
                }
                state.Collect = new HoldAction(tuning.CollectSeconds);
                state.Events.Add(FenceEvent.CollectStarted);
            }

            switch (state.Collect.Tick(input.HoldCollect, can, deltaTime))
            {
                case HoldResult.Cancelled:
                    state.Collect = null;
                    state.Events.Add(FenceEvent.CollectCancelled);
                    break;
                case HoldResult.Completed:
                    state.Collect = null;
                    state.WaitRelease = true;
                    // Junta lo que entra en la mochila; el resto queda sobre la mesa (la plata ocupa lugar).
                    int collected = bag.AddCash(state.TableCash);
                    state.LastCollected = collected;
                    state.TableCash -= collected;
                    state.Events.Add(FenceEvent.Collected);
                    break;
            }
        }

        private static void UpdateRelocation(FenceState state, float distance, FenceTuning tuning,
            IReadOnlyList<FenceSpot> spots, float deltaTime)
        {
            if (spots.Count < 2) return;
            state.RelocateTimer -= deltaTime;
            if (state.RelocateTimer > 0f) return;
            if (state.TableCash > 0 || state.Trading || !state.Offer.IsEmpty) return;
            if (distance < tuning.RelocateMinDistance) return;
            state.Spot = (state.Spot + 1) % spots.Count;
            state.RelocateTimer = tuning.RelocateSeconds;
            state.Collect = null;
            state.Events.Add(FenceEvent.Relocated);
        }

        /// <summary>Lo que paga por un objeto, al peso; <paramref name="factor"/> es la fama.</summary>
        public static int PriceOf(LootItem item, FenceTuning tuning, float factor = 1f)
        {
            if (item.IsChip) return (int)MathF.Round(tuning.ChipPrice * factor);
            // Al peso, como en el género (el precio de la etiqueta más el bono, sin redondear a cientos).
            return (int)MathF.Round(item.Value * tuning.PriceRate * factor);
        }

        /// <summary>Lo que se le puede ofrecer: todo menos la plata.</summary>
        public static bool CanOffer(LootItem item) => !item.IsCash;

        /// <summary>Lo que paga por todo lo ofrecido.</summary>
        public static int OfferValue(FenceState state, FenceTuning tuning)
        {
            int total = 0;
            foreach (GridItem item in state.Offer.Items) total += PriceOf(item.Item, tuning, state.PriceFactor) * item.Count;
            return total;
        }

        /// <summary>Acepta lo ofrecido: los objetos se van y la plata queda sobre la mesa. Devuelve cuánto pagó.</summary>
        public static int Sell(FenceState state, FenceTuning tuning)
        {
            if (!state.Trading || state.Offer.IsEmpty) return 0;
            int paid = OfferValue(state, tuning);
            state.Offer.Clear();
            state.TableCash += paid;
            state.LastSale = paid;
            state.Events.Add(FenceEvent.Sold);
            return paid;
        }

        /// <summary>Cierra la ventana: lo que quedó ofrecido sin vender vuelve a la mochila (si entra).</summary>
        public static void CloseTrade(FenceState state, Backpack bag)
        {
            if (!state.Trading) return;
            GridInventory.MoveAll(state.Offer, bag.Grid);
            state.Trading = false;
            state.Events.Add(FenceEvent.TradeClosed);
        }
    }
}
