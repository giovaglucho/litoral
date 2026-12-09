using LiteNetLib.Utils;

namespace Litoral.Net
{
    /// <summary>
    /// Un pedido sobre los objetos (F2 parte C). El objeto se nombra por una celda que ocupa (no por su nombre ni por un
    /// número propio): el servidor lo busca en su grilla, así que el cliente no puede inventar objetos.
    /// </summary>
    public struct HeistRequest
    {
        public HeistRequestKind Kind;
        public HeistGrid From;
        public byte ItemX, ItemY;
        public HeistGrid To;
        public byte X, Y;
        public bool Rotated;

        public const int Size = 8;

        public void Write(NetDataWriter writer)
        {
            writer.Put((byte)Kind);
            writer.Put((byte)From);
            writer.Put(ItemX);
            writer.Put(ItemY);
            writer.Put((byte)To);
            writer.Put(X);
            writer.Put(Y);
            writer.Put(Rotated);
        }

        public static bool TryRead(NetDataReader reader, out HeistRequest request)
        {
            request = default;
            if (reader.AvailableBytes < Size) return false;
            request.Kind = (HeistRequestKind)reader.GetByte();
            request.From = (HeistGrid)reader.GetByte();
            request.ItemX = reader.GetByte();
            request.ItemY = reader.GetByte();
            request.To = (HeistGrid)reader.GetByte();
            request.X = reader.GetByte();
            request.Y = reader.GetByte();
            request.Rotated = reader.GetBool();
            return request.Kind >= HeistRequestKind.Move && request.Kind <= HeistRequestKind.CloseContainer;
        }
    }
}
