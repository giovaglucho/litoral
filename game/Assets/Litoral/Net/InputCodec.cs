using System;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Cómo viaja lo que manda un jugador en un tick: 7 bytes (más 2 con el momento en que veía a los demás, F3, y 16 si
    /// hubo un viaje). El cliente predice con los
    /// controles ya redondeados (<see cref="Quantize"/>), así el servidor, que recibe exactamente lo mismo, llega al mismo
    /// resultado.
    /// </summary>
    public static class InputCodec
    {
        public const int Size = 7;
        public const int TeleportSize = 16;
        public const int ViewSize = 2;

        /// <summary>En el byte de la opción mantenida (que usa 4 bits): viene el momento en que veía a los demás.</summary>
        private const byte HasViewBit = 128;

        /// <summary>F3 parte C, en el mismo byte: X mantenida, E sobre otro jugador y "¡rendite!".</summary>
        private const byte SurrenderBit = 16, ArrestBit = 32, OrderBit = 64;

        private const byte Sprint = 1, Walk = 2, Aim = 4, Jump = 8, Crouch = 16, Mask = 32, Teleport = 64, TeleportFirst = 128;

        public static void Write(NetDataWriter writer, in CharacterInput input) => Write(writer, new PlayerCommand(input));

        public static void Write(NetDataWriter writer, in PlayerCommand command)
        {
            CharacterInput input = command.Input;
            writer.Put(ToSByte(input.MoveRight));
            writer.Put(ToSByte(input.MoveForward));
            writer.Put(YawToUShort(input.LookYaw));
            writer.Put((sbyte)Math.Clamp((int)MathF.Round(input.LookPitch), -90, 90));
            byte flags = 0;
            if (input.Sprint) flags |= Sprint;
            if (input.Walk) flags |= Walk;
            if (input.Aim) flags |= Aim;
            if (input.JumpPressed) flags |= Jump;
            if (input.CrouchPressed) flags |= Crouch;
            if (command.MaskHeld) flags |= Mask;
            if (command.Teleport) flags |= Teleport;
            if (command.Teleport && command.TeleportFirst) flags |= TeleportFirst;
            writer.Put(flags);
            byte held = (byte)Math.Clamp(command.HeldOption + 1, 0, 15);
            if (command.HasView) held |= HasViewBit;
            if (command.SurrenderHeld) held |= SurrenderBit;
            if (command.ArrestHeld) held |= ArrestBit;
            if (command.OrderPressed) held |= OrderBit;
            writer.Put(held);
            if (command.HasView) writer.Put((ushort)(command.ViewTime & 0xFFFF));
            if (!command.Teleport) return;
            writer.Put(command.TeleportPosition.X);
            writer.Put(command.TeleportPosition.Y);
            writer.Put(command.TeleportPosition.Z);
            writer.Put(command.TeleportYaw);
        }

        /// <summary>Lee un comando. False si el paquete está cortado.</summary>
        public static bool TryRead(NetDataReader reader, out PlayerCommand command)
        {
            command = default;
            if (reader.AvailableBytes < Size) return false;
            var input = new CharacterInput
            {
                MoveRight = reader.GetSByte() / 127f,
                MoveForward = reader.GetSByte() / 127f,
                LookYaw = reader.GetUShort() * 360f / 65536f,
                LookPitch = reader.GetSByte(),
            };
            byte flags = reader.GetByte();
            input.Sprint = (flags & Sprint) != 0;
            input.Walk = (flags & Walk) != 0;
            input.Aim = (flags & Aim) != 0;
            input.JumpPressed = (flags & Jump) != 0;
            input.CrouchPressed = (flags & Crouch) != 0;
            command.Input = input;
            command.MaskHeld = (flags & Mask) != 0;
            byte held = reader.GetByte();
            command.HeldOption = (sbyte)((held & 15) - 1);
            command.SurrenderHeld = (held & SurrenderBit) != 0;
            command.ArrestHeld = (held & ArrestBit) != 0;
            command.OrderPressed = (held & OrderBit) != 0;
            if ((held & HasViewBit) != 0)
            {
                if (reader.AvailableBytes < ViewSize) return false;
                command.HasView = true;
                command.ViewTime = reader.GetUShort();
            }
            if ((flags & Teleport) == 0) return true;
            if (reader.AvailableBytes < TeleportSize) return false;
            command.Teleport = true;
            command.TeleportFirst = (flags & TeleportFirst) != 0;
            command.TeleportPosition = new Vec3(reader.GetFloat(), reader.GetFloat(), reader.GetFloat());
            command.TeleportYaw = reader.GetFloat();
            return true;
        }

        public static CharacterInput Read(NetDataReader reader) => TryRead(reader, out PlayerCommand c) ? c.Input : default;

        /// <summary>Los controles tal como los va a ver el servidor (redondeados como en el paquete).</summary>
        public static CharacterInput Quantize(in CharacterInput input)
        {
            var writer = new NetDataWriter(false, Size);
            Write(writer, input);
            return Read(new NetDataReader(writer.CopyData()));
        }

        private static sbyte ToSByte(float axis) => (sbyte)Math.Clamp((int)MathF.Round(axis * 127f), -127, 127);

        internal static ushort YawToUShort(float yaw)
        {
            float normalized = yaw % 360f;
            if (normalized < 0f) normalized += 360f;
            return (ushort)((int)MathF.Round(normalized / 360f * 65536f) & 0xFFFF);
        }
    }
}
