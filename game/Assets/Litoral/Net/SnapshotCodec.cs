using System.Collections.Generic;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>Cómo viaja una foto de todos los personajes: el tick y, por personaje, 40 bytes.</summary>
    public static class SnapshotCodec
    {
        public static void Write(NetDataWriter writer, uint tick, IReadOnlyList<PlayerSnapshot> players)
        {
            writer.Put((byte)MessageType.Snapshot);
            writer.Put(tick);
            writer.Put((byte)players.Count);
            foreach (PlayerSnapshot p in players)
            {
                writer.Put(p.Id);
                Put(writer, p.Position);
                Put(writer, p.Velocity);
                writer.Put(p.FacingYaw);
                byte flags = (byte)((byte)p.Stance | ((byte)p.Gait << 1));
                if (p.Grounded) flags |= 0x40;
                if (p.Aiming) flags |= 0x80;
                writer.Put(flags);
                writer.Put(p.AirTime);
                writer.Put(p.Jumps);
                writer.Put(p.LastInput);
                byte role = 0;
                if (p.MaskOn) role |= 1;
                if (p.Robber) role |= 2;
                if (p.InCity) role |= 4;
                if (p.Police) role |= 8;
                if (p.Surrendered) role |= 16;
                if (p.Detained) role |= 32;
                if (p.Arrested) role |= 64;
                writer.Put(role);
            }
        }

        /// <summary>Lee una foto (el byte del tipo ya se leyó).</summary>
        public static uint Read(NetDataReader reader, List<PlayerSnapshot> players)
        {
            players.Clear();
            uint tick = reader.GetUInt();
            int count = reader.GetByte();
            for (int i = 0; i < count; i++)
            {
                var p = new PlayerSnapshot { Id = reader.GetByte(), Position = Get(reader), Velocity = Get(reader), FacingYaw = reader.GetFloat() };
                byte flags = reader.GetByte();
                p.Stance = (Stance)(flags & 1);
                p.Gait = (Gait)((flags >> 1) & 0x1F);
                p.Grounded = (flags & 0x40) != 0;
                p.Aiming = (flags & 0x80) != 0;
                p.AirTime = reader.GetFloat();
                p.Jumps = reader.GetByte();
                p.LastInput = reader.GetUInt();
                byte role = reader.GetByte();
                p.MaskOn = (role & 1) != 0;
                p.Robber = (role & 2) != 0;
                p.InCity = (role & 4) != 0;
                p.Police = (role & 8) != 0;
                p.Surrendered = (role & 16) != 0;
                p.Detained = (role & 32) != 0;
                p.Arrested = (role & 64) != 0;
                players.Add(p);
            }
            return tick;
        }

        private static void Put(NetDataWriter writer, Vec3 v)
        {
            writer.Put(v.X);
            writer.Put(v.Y);
            writer.Put(v.Z);
        }

        private static Vec3 Get(NetDataReader reader) => new Vec3(reader.GetFloat(), reader.GetFloat(), reader.GetFloat());
    }
}
