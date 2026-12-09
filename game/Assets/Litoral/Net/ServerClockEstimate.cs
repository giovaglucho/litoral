using System;

namespace Litoral.Net
{
    /// <summary>
    /// Hora del servidor según el cliente: avanza con el reloj propio y se acomoda de a poco a la hora de las fotos que
    /// llegan (si se va lejos, salta). Con eso se elige qué momento dibujar de los demás.
    /// </summary>
    public sealed class ServerClockEstimate
    {
        private double time;
        private bool started;

        public double Time => time;
        public bool Started => started;

        public void Advance(double seconds)
        {
            if (started) time += seconds;
        }

        public void Observe(double serverTime)
        {
            if (!started || Math.Abs(serverTime - time) > 0.25)
            {
                time = serverTime;
                started = true;
                return;
            }
            time += (serverTime - time) * 0.1;
        }
    }
}
