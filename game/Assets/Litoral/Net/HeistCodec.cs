using System;
using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Robbery;

namespace Litoral.Net
{
    /// <summary>
    /// F2 parte C: cómo viaja el golpe chico. Lo "compartido" (el local, la alarma, los empleados y los clientes) va a
    /// todos; lo "privado" (el menú, la barra de la acción, el mueble abierto y la fila de objetos) va solo al que roba;
    /// la mochila va a su dueño. El cliente lo copia sobre su <see cref="HeistState"/> y no decide nada.
    /// Lo tapado de un mueble viaja sin nombre ni valor (solo el tamaño): nadie sabe qué es hasta que se revela.
    /// </summary>
    public static class HeistCodec
    {
        /// <summary>Nombre de un objeto todavía tapado (el cliente lo dibuja tapado).</summary>
        public const string HiddenName = "?";

        // ------------------------------------------------------------------ compartido

        public static void WriteShared(NetDataWriter w, HeistState s)
        {
            w.Put((byte)s.Outcome);
            byte flags = 0;
            if (s.Started) flags |= 1;
            if (s.HasKey) flags |= 2;
            if (s.NeighborCallPending) flags |= 4;
            if (s.ReadyToReopen) flags |= 8;
            w.Put(flags);
            w.Put((byte)s.Alarm);
            w.Put(Tenths(s.AlarmCountdown));
            w.Put(Tenths(s.NeighborCallTimer));
            w.Put((byte)s.ServiceDoor);
            w.Put((byte)s.Police);
            w.Put(Tenths(s.ReopenTimer));
            w.Put((byte)s.Fixtures.Length);
            foreach (FixtureRuntime f in s.Fixtures) w.Put((byte)((f.Opened ? 1 : 0) | (f.Smashed ? 2 : 0)));
            w.Put((byte)s.Employees.Length);
            foreach (EmployeeRuntime e in s.Employees) w.Put((byte)((int)e.State | (e.GaveKey ? 0x80 : 0)));
            w.Put((byte)s.Customers.Length);
            foreach (CustomerRuntime c in s.Customers)
            {
                w.Put((byte)c.State);
                PutVec(w, c.Body.Position);
                PutVec(w, c.Body.Velocity);
                w.Put(InputCodec.YawToUShort(c.Body.FacingYaw));
                w.Put((byte)c.Body.Stance);
            }
        }

        public static void ReadShared(NetDataReader r, HeistState s)
        {
            s.Outcome = (HeistOutcome)r.GetByte();
            byte flags = r.GetByte();
            s.Started = (flags & 1) != 0;
            s.HasKey = (flags & 2) != 0;
            s.NeighborCallPending = (flags & 4) != 0;
            s.ReadyToReopen = (flags & 8) != 0;
            s.Alarm = (AlarmState)r.GetByte();
            s.AlarmCountdown = r.GetUShort() / 10f;
            s.NeighborCallTimer = r.GetUShort() / 10f;
            s.ServiceDoor = (DoorState)r.GetByte();
            s.Police = (PoliceState)r.GetByte();
            s.ReopenTimer = r.GetUShort() / 10f;
            int fixtures = r.GetByte();
            for (int i = 0; i < fixtures; i++)
            {
                byte f = r.GetByte();
                if (i >= s.Fixtures.Length) continue;
                s.Fixtures[i].Opened = (f & 1) != 0;
                s.Fixtures[i].Smashed = (f & 2) != 0;
            }
            int employees = r.GetByte();
            for (int i = 0; i < employees; i++)
            {
                byte e = r.GetByte();
                if (i >= s.Employees.Length) continue;
                s.Employees[i].State = (EmployeeState)(e & 0x7f);
                s.Employees[i].GaveKey = (e & 0x80) != 0;
            }
            int customers = r.GetByte();
            for (int i = 0; i < customers; i++)
            {
                var state = (CustomerState)r.GetByte();
                Vec3 position = GetVec(r), velocity = GetVec(r);
                float yaw = r.GetUShort() * 360f / 65536f;
                var stance = (Stance)r.GetByte();
                if (i >= s.Customers.Length) continue;
                CustomerRuntime c = s.Customers[i];
                c.State = state;
                c.Body.Position = position;
                c.Body.Velocity = velocity;
                c.Body.FacingYaw = yaw;
                c.Body.Stance = stance;
            }
        }

        // ------------------------------------------------------------------ privado (solo el que roba)

        public static void WritePrivate(NetDataWriter w, HeistState s)
        {
            w.Put((sbyte)s.ThiefRoom);
            HeistMenu menu = s.Menu;
            w.Put((byte)menu.Kind);
            w.Put((sbyte)menu.Index);
            PutVec(w, menu.Anchor);
            w.Put((byte)menu.Options.Count);
            foreach (HeistOption o in menu.Options)
            {
                w.Put((byte)o.Action);
                w.Put((byte)o.Blocked);
            }
            w.Put(s.Active != null);
            if (s.Active != null)
            {
                w.Put(s.Active.Duration);
                w.Put(s.Active.Elapsed);
                w.Put((byte)((s.Active.Active ? 1 : 0) | (s.Active.Done ? 2 : 0)));
            }
            w.Put((byte)s.ActiveAction);
            w.Put((byte)s.ActiveKind);
            w.Put((sbyte)s.ActiveIndex);
            w.Put(s.WaitRelease);

            w.Put((sbyte)s.BrowsingFixture);
            if (s.BrowsingFixture >= 0)
            {
                FixtureRuntime fixture = s.Fixtures[s.BrowsingFixture];
                WriteGrid(w, fixture.Contents, fixture.Hidden);
                w.Put((byte)fixture.Hidden.Count);
                foreach (GridItem hidden in fixture.Hidden) w.Put((byte)IndexOf(fixture.Contents, hidden));
                w.Put((byte)s.Taking.Count);
                foreach (PendingTake take in s.Taking)
                {
                    w.Put((byte)IndexOf(fixture.Contents, take.Item));
                    w.Put((byte)take.X);
                    w.Put((byte)take.Y);
                    w.Put((byte)((take.Rotated ? 1 : 0) | (take.Quick ? 2 : 0) | (take.To == fixture.Contents ? 4 : 0)));
                }
            }
            w.Put(Hundredths(s.TakeTimer));
            w.Put(Hundredths(s.RevealTimer));

            w.Put(s.LastCash);
            w.Put((sbyte)s.LastLootFixture);
            w.Put(s.LastLoot != null ? s.LastLoot.Cash : 0);
            w.Put((byte)(s.LastLoot != null ? Math.Min(s.LastLoot.Items.Count, 255) : 0));
            w.Put(s.LastBonus ?? "");
            w.Put(s.TakenValue);
            w.Put(s.LostValue);
        }

        /// <summary>Lo privado sobre el estado del cliente. <paramref name="bag"/>: la grilla de la mochila (adonde van los objetos).</summary>
        public static void ReadPrivate(NetDataReader r, HeistState s, GridInventory bag)
        {
            s.ThiefRoom = r.GetSByte();
            s.Menu.Clear();
            s.Menu.Kind = (HeistSpotKind)r.GetByte();
            s.Menu.Index = r.GetSByte();
            s.Menu.Anchor = GetVec(r);
            int options = r.GetByte();
            for (int i = 0; i < options; i++)
            {
                var action = (HeistAction)r.GetByte();
                var blocked = (BlockReason)r.GetByte();
                s.Menu.Options.Add(new HeistOption(action, blocked));
            }
            if (r.GetBool())
            {
                float duration = r.GetFloat(), elapsed = r.GetFloat();
                byte flags = r.GetByte();
                if (s.Active == null || Math.Abs(s.Active.Duration - duration) > 0.0001f) s.Active = new HoldAction(duration);
                s.Active.Restore(elapsed, (flags & 1) != 0, (flags & 2) != 0);
            }
            else s.Active = null;
            s.ActiveAction = (HeistAction)r.GetByte();
            s.ActiveKind = (HeistSpotKind)r.GetByte();
            s.ActiveIndex = r.GetSByte();
            s.WaitRelease = r.GetBool();

            int browsing = r.GetSByte();
            s.Taking.Clear();
            if (browsing >= 0 && browsing < s.Fixtures.Length)
            {
                FixtureRuntime fixture = s.Fixtures[browsing];
                GridInventory contents = ReadGrid(r);
                if (!Same(fixture.Contents, contents)) fixture.Contents = contents;
                fixture.Hidden.Clear();
                int hidden = r.GetByte();
                for (int i = 0; i < hidden; i++)
                {
                    int at = r.GetByte();
                    if (at < fixture.Contents.Items.Count) fixture.Hidden.Add(fixture.Contents.Items[at]);
                }
                int taking = r.GetByte();
                for (int i = 0; i < taking; i++)
                {
                    int at = r.GetByte();
                    int x = r.GetByte(), y = r.GetByte();
                    byte flags = r.GetByte();
                    if (at >= fixture.Contents.Items.Count) continue;
                    s.Taking.Add(new PendingTake
                    {
                        Item = fixture.Contents.Items[at],
                        To = (flags & 4) != 0 ? fixture.Contents : bag,
                        X = x,
                        Y = y,
                        Rotated = (flags & 1) != 0,
                        Quick = (flags & 2) != 0,
                    });
                }
            }
            s.BrowsingFixture = browsing < s.Fixtures.Length ? browsing : -1;
            s.TakeTimer = r.GetUShort() / 100f;
            s.RevealTimer = r.GetUShort() / 100f;

            s.LastCash = r.GetInt();
            s.LastLootFixture = r.GetSByte();
            int lootCash = r.GetInt();
            int lootItems = r.GetByte();
            var loot = new LootContents { Cash = lootCash };
            for (int i = 0; i < lootItems; i++) loot.Items.Add(new LootItem(HiddenName, 0));
            s.LastLoot = loot;
            string bonus = r.GetString();
            s.LastBonus = bonus.Length > 0 ? bonus : null;
            s.TakenValue = r.GetInt();
            s.LostValue = r.GetInt();
        }

        /// <summary>Sin privado (el que mira desde afuera): ni menú, ni acción, ni mueble abierto.</summary>
        public static void ClearPrivate(HeistState s)
        {
            s.Menu.Clear();
            s.Active = null;
            s.WaitRelease = false;
            s.BrowsingFixture = -1;
            s.Taking.Clear();
            s.TakeTimer = 0f;
            s.RevealTimer = 0f;
            s.ThiefRoom = -1;
        }

        // ------------------------------------------------------------------ grillas

        public static void WriteGrid(NetDataWriter w, GridInventory grid, ICollection<GridItem> hidden = null)
        {
            if (grid == null)
            {
                w.Put((byte)0);
                w.Put((byte)0);
                return;
            }
            w.Put((byte)grid.Width);
            w.Put((byte)grid.Height);
            w.Put((byte)grid.Items.Count);
            foreach (GridItem item in grid.Items)
            {
                bool secret = hidden != null && hidden.Contains(item);
                LootItem loot = item.Item;
                w.Put(secret ? HiddenName : loot.Name);
                w.Put(secret ? 0 : loot.Value);
                w.Put((byte)loot.Width);
                w.Put((byte)loot.Height);
                w.Put((byte)(secret ? 0 : (int)loot.Rarity));
                w.Put(secret ? 1 : loot.StackLimit);
                w.Put((byte)((item.Rotated ? 1 : 0) | (!secret && loot.Opens ? 2 : 0)));
                w.Put((byte)item.X);
                w.Put((byte)item.Y);
                w.Put(secret ? 1 : item.Count);
            }
        }

        public static GridInventory ReadGrid(NetDataReader r)
        {
            int width = r.GetByte(), height = r.GetByte();
            if (width == 0 || height == 0) return null;
            var grid = new GridInventory(width, height);
            int count = r.GetByte();
            for (int i = 0; i < count; i++)
            {
                string name = r.GetString();
                int value = r.GetInt();
                int w = r.GetByte(), h = r.GetByte();
                var rarity = (ItemRarity)r.GetByte();
                int stack = r.GetInt();
                byte flags = r.GetByte();
                int x = r.GetByte(), y = r.GetByte();
                int amount = r.GetInt();
                var item = new LootItem(name, value, w, h, rarity, stack, (flags & 2) != 0);
                grid.TryPlace(item, x, y, (flags & 1) != 0, amount);
            }
            return grid;
        }

        /// <summary>Las dos grillas tienen lo mismo en los mismos lugares (para no reemplazar la del cliente sin necesidad).</summary>
        public static bool Same(GridInventory a, GridInventory b)
        {
            if (a == null || b == null) return a == b;
            if (a.Width != b.Width || a.Height != b.Height || a.Items.Count != b.Items.Count) return false;
            for (int i = 0; i < a.Items.Count; i++)
            {
                GridItem x = a.Items[i], y = b.Items[i];
                if (x.X != y.X || x.Y != y.Y || x.Rotated != y.Rotated || x.Count != y.Count
                    || x.Item.Name != y.Item.Name || x.Item.Value != y.Item.Value) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ avisos

        public static void WriteEvents(NetDataWriter w, IReadOnlyList<HeistEvent> events)
        {
            int count = Math.Min(events.Count, 255);
            w.Put((byte)count);
            for (int i = 0; i < count; i++) w.Put((byte)events[i]);
        }

        public static void ReadEvents(NetDataReader r, List<HeistEvent> into)
        {
            into.Clear();
            int count = r.GetByte();
            for (int i = 0; i < count; i++) into.Add((HeistEvent)r.GetByte());
        }

        // ------------------------------------------------------------------ números

        private static int IndexOf(GridInventory grid, GridItem item)
        {
            if (grid == null) return 255;
            for (int i = 0; i < grid.Items.Count; i++) if (grid.Items[i] == item) return i;
            return 255;
        }

        private static ushort Tenths(float seconds) => (ushort)Math.Clamp((int)MathF.Ceiling(seconds * 10f), 0, ushort.MaxValue);
        private static ushort Hundredths(float seconds) => (ushort)Math.Clamp((int)MathF.Round(seconds * 100f), 0, ushort.MaxValue);

        private static void PutVec(NetDataWriter w, Vec3 v)
        {
            w.Put(v.X);
            w.Put(v.Y);
            w.Put(v.Z);
        }

        private static Vec3 GetVec(NetDataReader r) => new Vec3(r.GetFloat(), r.GetFloat(), r.GetFloat());
    }
}
