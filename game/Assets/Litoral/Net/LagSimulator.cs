using System;
using System.Collections.Generic;

namespace Litoral.Net
{
    /// <summary>
    /// Internet de mentira para probar en la misma PC (F1): retiene cada paquete un rato (con algo de variación) y tira
    /// algunos. Se usa en el cliente, para lo que sale y para lo que entra.
    /// </summary>
    public sealed class LagSimulator
    {
        private readonly List<(double due, byte[] data)> queue = new List<(double, byte[])>();
        private readonly Random random;
        private double lastDue;

        public LagSimulator(int seed) => random = new Random(seed);

        /// <summary>Demora de ida (ms).</summary>
        public int DelayMs { get; set; }

        /// <summary>Variación de la demora, más o menos (ms).</summary>
        public int JitterMs { get; set; }

        /// <summary>Porcentaje de paquetes que se pierden.</summary>
        public float LossPercent { get; set; }

        public int Dropped { get; private set; }

        public bool Enabled => DelayMs > 0 || LossPercent > 0f;

        public void Push(byte[] data, double now, bool canDrop = true)
        {
            if (canDrop && random.NextDouble() * 100.0 < LossPercent)
            {
                Dropped++;
                return;
            }
            int jitter = JitterMs > 0 ? random.Next(-JitterMs, JitterMs + 1) : 0;
            // F3 parte C: nunca antes que el anterior. Lo que llega junto (una ventana lenta lee varios paquetes de una vez)
            // salía desordenado por la variación, y un mensaje confiable viejo podía pisar al nuevo.
            double due = Math.Max(now + Math.Max(0, DelayMs + jitter) / 1000.0, lastDue);
            lastDue = due;
            queue.Add((due, data));
        }

        public bool TryPop(double now, out byte[] data)
        {
            int best = -1;
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].due <= now && (best < 0 || queue[i].due < queue[best].due)) best = i;
            }
            if (best < 0)
            {
                data = null;
                return false;
            }
            data = queue[best].data;
            queue.RemoveAt(best);
            return true;
        }
    }
}
