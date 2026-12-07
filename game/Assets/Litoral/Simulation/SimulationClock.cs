using System;

namespace Litoral.Simulation
{
    /// <summary>
    /// Reloj de tick fijo de la simulación. Acumula el tiempo real que le pasa
    /// la presentación y dice cuántos ticks fijos corresponde simular.
    /// No depende de UnityEngine: se usa igual en el cliente y en el servidor.
    /// </summary>
    public sealed class SimulationClock
    {
        private readonly int maxTicksPerAdvance;
        private double accumulatedSeconds;

        public SimulationClock(int ticksPerSecond, int maxTicksPerAdvance)
        {
            if (ticksPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
            if (maxTicksPerAdvance <= 0) throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance));

            TicksPerSecond = ticksPerSecond;
            TickDuration = 1.0 / ticksPerSecond;
            this.maxTicksPerAdvance = maxTicksPerAdvance;
        }

        public int TicksPerSecond { get; }

        /// <summary>Duración de un tick, en segundos.</summary>
        public double TickDuration { get; }

        /// <summary>Cantidad total de ticks simulados desde el inicio.</summary>
        public long CurrentTick { get; private set; }

        /// <summary>
        /// Avanza el reloj y devuelve cuántos ticks hay que simular ahora.
        /// Si el juego se trabó mucho, se limita a <c>maxTicksPerAdvance</c>
        /// para no entrar en una espiral de recuperación.
        /// </summary>
        public int Advance(double elapsedSeconds)
        {
            if (elapsedSeconds < 0) throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            accumulatedSeconds += elapsedSeconds;
            // Tolerancia mínima para errores de redondeo de punto flotante.
            int ticks = (int)Math.Floor((accumulatedSeconds + 1e-9) / TickDuration);

            if (ticks > maxTicksPerAdvance)
            {
                ticks = maxTicksPerAdvance;
                accumulatedSeconds = 0;
            }
            else
            {
                accumulatedSeconds = Math.Max(0, accumulatedSeconds - ticks * TickDuration);
            }

            CurrentTick += ticks;
            return ticks;
        }
    }
}
