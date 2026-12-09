using System.Collections.Generic;

namespace Litoral.Client.Red
{
    /// <summary>Avisos de la partida en red ("Juan entró a la partida") que la pantalla muestra en la lista de abajo.</summary>
    public static class NetFeed
    {
        private static readonly Queue<string> pending = new Queue<string>();

        public static void Add(string text)
        {
            if (!string.IsNullOrEmpty(text)) pending.Enqueue(text);
        }

        public static bool TryTake(out string text)
        {
            if (pending.Count > 0)
            {
                text = pending.Dequeue();
                return true;
            }
            text = null;
            return false;
        }
    }
}
