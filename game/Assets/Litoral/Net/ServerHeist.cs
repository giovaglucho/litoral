using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// F2 parte C: el golpe chico corre en el servidor. Un local, un ladrón a la vez (el "actor"): el que lo empezó hasta
    /// que termina, o si no, el jugador más cerca de la puerta (prefiere a los ladrones). El actor manda qué opción del
    /// menú mantiene y pide mover objetos; el servidor decide y la plata y los objetos se mueven acá, en la mochila de
    /// cada jugador. Varios ladrones en el mismo local llegan en F4.
    /// </summary>
    public sealed class ServerHeist
    {
        /// <summary>A cuántos metros de la puerta un jugador puede pasar a ser el actor.</summary>
        public const float ActorRange = 30f;

        private readonly ShopLayout layout;
        private readonly HeistTuning tuning;
        private readonly Func<ServerPlayer, float> extraLootChance;
        private readonly CharacterState nobody = new CharacterState { Position = new Vec3(-100000f, -1000f, -100000f) };
        private readonly Backpack nobodyBag = new Backpack(1, 1);
        private int seed;

        public ServerHeist(ShopLayout layout, HeistTuning tuning, int seed, Func<ServerPlayer, float> extraLootChance = null)
        {
            this.layout = layout ?? throw new ArgumentNullException(nameof(layout));
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.seed = seed;
            this.extraLootChance = extraLootChance;
            State = new HeistState(layout, this.seed++);
        }

        public HeistState State { get; private set; }
        public ShopLayout Layout => layout;
        public HeistTuning Tuning => tuning;

        /// <summary>Cuántas veces abrió el local (cambia cuando vuelve a abrir: el cliente arranca de cero).</summary>
        public byte Generation { get; private set; }

        /// <summary>F3 parte B: cómo se llama el local en el registro de la policía ("el kiosco").</summary>
        public string PlaceName { get; set; } = "un local";

        /// <summary>F3 parte B: dónde está (para la marca de alarma, que no es exacta).</summary>
        public Vec3 Place => layout.FrontDoorOutside;

        /// <summary>El jugador que está robando (o el que tiene el menú); null si no hay nadie cerca.</summary>
        public ServerPlayer Actor { get; private set; }

        /// <summary>Un tick del local con el actor, sus controles y su mochila.</summary>
        public void Tick(IEnumerable<ServerPlayer> players, float deltaTime)
        {
            ChooseActor(players);
            ServerPlayer actor = Actor;
            var input = new HeistInput
            {
                HeldOption = actor != null ? actor.HeldOption : -1,
                ExtraLootChance = actor != null && extraLootChance != null ? extraLootChance(actor) : 0f,
            };
            bool robber = actor != null && actor.Role != null && actor.Role.IsRobber;
            HeistSystem.Tick(State, actor != null ? actor.State : nobody, robber, input, actor != null ? actor.Bag : nobodyBag,
                tuning, layout, deltaTime);
            if (State.ReadyToReopen)
            {
                State = new HeistState(layout, seed++);
                Generation++;
                Actor = null;
            }
        }

        /// <summary>
        /// El que roba se queda con el local hasta que termina. Si nadie empezó, el local es del más cerca de la puerta
        /// (prefiere a los ladrones); F3 parte E: con grupos, si otro queda claramente más cerca, pasa a ser de él.
        /// </summary>
        private void ChooseActor(IEnumerable<ServerPlayer> players)
        {
            ServerPlayer keep = Actor;
            bool present = false;
            if (keep != null)
            {
                foreach (ServerPlayer p in players) present |= p == keep;
                bool owner = State.Started && State.Outcome == HeistOutcome.InProgress;
                if (present && owner) return;
            }
            ServerPlayer best = null;
            float bestScore = float.PositiveInfinity;
            foreach (ServerPlayer p in players)
            {
                if (p.Bag == null) continue;
                float score = Score(p);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            // Se queda con el que lo tenía salvo que otro esté claramente más cerca (sin saltar de uno a otro).
            if (keep != null && present && Distance(keep) <= ActorRange && (best == null || Score(keep) <= bestScore + SwitchMargin)) return;
            if (keep != null) Release();
            Actor = best;
        }

        /// <summary>Cuánto más cerca tiene que estar otro para quedarse con el local (metros).</summary>
        public const float SwitchMargin = 1.5f;

        private float Score(ServerPlayer p)
        {
            float d = Distance(p);
            if (d > ActorRange) return float.PositiveInfinity;
            return d + (p.Role != null && p.Role.IsRobber ? 0f : 1000f);
        }

        private float Distance(ServerPlayer p) =>
            layout.IsInside(p.State.Position) ? 0f : (p.State.Position - layout.FrontDoorOutside).HorizontalLength;

        /// <summary>El actor se fue (o se alejó): se cierra lo que tenía abierto y se corta lo que estaba haciendo.</summary>
        private void Release()
        {
            HeistSystem.CloseContainer(State);
            State.Menu.Clear();
            State.Active = null;
            State.WaitRelease = false;
            Actor = null;
        }

        /// <summary>Un jugador se fue de la partida: si era el actor, deja de serlo.</summary>
        public void Remove(ServerPlayer player)
        {
            if (Actor == player) Release();
        }

        /// <summary>
        /// Un pedido de mover un objeto. Entre el mueble abierto y la mochila solo lo puede pedir el actor (y pasa por la
        /// fila del golpe); acomodar la propia mochila lo puede pedir cualquiera. Devuelve si se aceptó.
        /// </summary>
        public bool Request(ServerPlayer player, in HeistRequest request)
        {
            if (player == null || player.Bag == null) return false;
            if (request.Kind == HeistRequestKind.CloseContainer)
            {
                if (player != Actor) return false;
                HeistSystem.CloseContainer(State);
                return true;
            }
            GridInventory container = player == Actor && State.BrowsingFixture >= 0 ? State.Fixtures[State.BrowsingFixture].Contents : null;
            GridInventory from = Grid(request.From, player.Bag, container);
            GridInventory to = Grid(request.To, player.Bag, container);
            if (from == null || to == null) return false;
            GridItem item = from.ItemAt(request.ItemX, request.ItemY);
            if (item == null) return false;
            bool quick = request.Kind == HeistRequestKind.QuickMove;
            if (from == player.Bag.Grid && to == player.Bag.Grid)
                return !quick && GridInventory.TryMove(from, item, to, request.X, request.Y, request.Rotated);
            return HeistSystem.RequestMove(State, from, item, to, request.X, request.Y, request.Rotated, quick);
        }

        private static GridInventory Grid(HeistGrid which, Backpack bag, GridInventory container) =>
            which == HeistGrid.Bag ? bag.Grid : which == HeistGrid.Container ? container : null;
    }
}
