using System;
using LiteNetLib.Utils;
using Litoral.Simulation.Characters;

namespace Litoral.Net
{
    /// <summary>
    /// Cómo viajan los controles de un tick (6 bytes). El cliente predice con los controles ya redondeados
    /// (<see cref="Quantize"/>), así el servidor, que recibe exactamente lo mismo, llega al mismo resultado.
    /// </summary>
    public static class InputCodec
    {
        public const int Size = 6;

        public static void Write(NetDataWriter writer, in CharacterInput input)
        {
            writer.Put(ToSByte(input.MoveRight));
            writer.Put(ToSByte(input.MoveForward));
            writer.Put(YawToUShort(input.LookYaw));
            writer.Put((sbyte)Math.Clamp((int)MathF.Round(input.LookPitch), -90, 90));
            byte flags = 0;
            if (input.Sprint) flags |= 1;
            if (input.Walk) flags |= 2;
            if (input.Aim) flags |= 4;
            if (input.JumpPressed) flags |= 8;
            if (input.CrouchPressed) flags |= 16;
            writer.Put(flags);
        }

        public static CharacterInput Read(NetDataReader reader)
        {
            var input = new CharacterInput
            {
                MoveRight = reader.GetSByte() / 127f,
                MoveForward = reader.GetSByte() / 127f,
                LookYaw = reader.GetUShort() * 360f / 65536f,
                LookPitch = reader.GetSByte(),
            };
            byte flags = reader.GetByte();
            input.Sprint = (flags & 1) != 0;
            input.Walk = (flags & 2) != 0;
            input.Aim = (flags & 4) != 0;
            input.JumpPressed = (flags & 8) != 0;
            input.CrouchPressed = (flags & 16) != 0;
            return input;
        }

        /// <summary>Los controles tal como los va a ver el servidor (redondeados como en el paquete).</summary>
        public static CharacterInput Quantize(in CharacterInput input)
        {
            var writer = new NetDataWriter(false, Size);
            Write(writer, input);
            return Read(new NetDataReader(writer.CopyData()));
        }

        private static sbyte ToSByte(float axis) => (sbyte)Math.Clamp((int)MathF.Round(axis * 127f), -127, 127);

        private static ushort YawToUShort(float yaw)
        {
            float normalized = yaw % 360f;
            if (normalized < 0f) normalized += 360f;
            return (ushort)((int)MathF.Round(normalized / 360f * 65536f) & 0xFFFF);
        }
    }
}
