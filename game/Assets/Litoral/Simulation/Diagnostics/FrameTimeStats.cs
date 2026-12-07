using System;
using System.Collections.Generic;

namespace Litoral.Simulation.Diagnostics
{
    /// <summary>
    /// Junta la duración de cada cuadro y calcula los números de rendimiento:
    /// FPS promedio, FPS mínimo y "1% más lento" (promedio de los cuadros del 1% más lento, en FPS).
    /// </summary>
    public sealed class FrameTimeStats
    {
        private readonly List<double> frameSeconds = new List<double>(8192);
        private double totalSeconds;

        public int Count => frameSeconds.Count;
        public double TotalSeconds => totalSeconds;

        public void Add(double seconds)
        {
            if (seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return;
            frameSeconds.Add(seconds);
            totalSeconds += seconds;
        }

        public void Clear()
        {
            frameSeconds.Clear();
            totalSeconds = 0;
        }

        /// <summary>Cuadros por segundo en todo el período (cuadros / tiempo total).</summary>
        public double AverageFps => totalSeconds > 0 ? frameSeconds.Count / totalSeconds : 0;

        /// <summary>FPS del cuadro más lento.</summary>
        public double MinFps
        {
            get
            {
                double slowest = 0;
                foreach (double s in frameSeconds) slowest = Math.Max(slowest, s);
                return slowest > 0 ? 1.0 / slowest : 0;
            }
        }

        /// <summary>FPS promedio de los cuadros más lentos que suman <paramref name="fraction"/> del total (0,01 = 1%).</summary>
        public double SlowestFractionFps(double fraction)
        {
            if (frameSeconds.Count == 0) return 0;
            var sorted = new List<double>(frameSeconds);
            sorted.Sort((a, b) => b.CompareTo(a));
            int n = Math.Max(1, (int)Math.Ceiling(sorted.Count * fraction));
            double sum = 0;
            for (int i = 0; i < n; i++) sum += sorted[i];
            return n / sum;
        }

        public double OnePercentLowFps => SlowestFractionFps(0.01);
    }
}
