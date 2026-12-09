using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Fotos recibidas de otro jugador, por hora del servidor. Se lo dibuja un poco en el pasado (unos 100 ms), entre las
    /// dos fotos que rodean ese momento: se ve suave aunque las fotos lleguen a destiempo o se pierda alguna.
    /// </summary>
    public sealed class RemoteBuffer
    {
        private readonly List<(double time, PlayerSnapshot snapshot)> items = new List<(double, PlayerSnapshot)>();

        public int Count => items.Count;

        public double NewestTime => items.Count > 0 ? items[items.Count - 1].time : double.NegativeInfinity;

        public void Add(double serverTime, in PlayerSnapshot snapshot)
        {
            int i = items.Count;
            while (i > 0 && items[i - 1].time > serverTime) i--;
            if (i > 0 && items[i - 1].time == serverTime) return; // repetida
            items.Insert(i, (serverTime, snapshot));
            // Se guarda solo el último segundo
            while (items.Count > 2 && items[items.Count - 1].time - items[0].time > 1.0) items.RemoveAt(0);
        }

        /// <summary>Cómo estaba en <paramref name="renderTime"/> (hora del servidor). False si todavía no hay fotos.</summary>
        public bool Sample(double renderTime, out PlayerSnapshot result)
        {
            result = default;
            if (items.Count == 0) return false;
            if (renderTime <= items[0].time)
            {
                result = items[0].snapshot;
                return true;
            }
            for (int i = 1; i < items.Count; i++)
            {
                if (items[i].time < renderTime) continue;
                (double ta, PlayerSnapshot a) = items[i - 1];
                (double tb, PlayerSnapshot b) = items[i];
                float t = (float)((renderTime - ta) / Math.Max(1e-6, tb - ta));
                result = t < 0.5f ? a : b;
                result.Position = Lerp(a.Position, b.Position, t);
                result.Velocity = Lerp(a.Velocity, b.Velocity, t);
                result.FacingYaw = LerpAngle(a.FacingYaw, b.FacingYaw, t);
                result.AirTime = a.AirTime + (b.AirTime - a.AirTime) * t;
                result.Jumps = a.Jumps;
                return true;
            }
            result = items[items.Count - 1].snapshot; // sin fotos nuevas: se queda en la última (no adivina)
            return true;
        }

        private static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;

        public static float LerpAngle(float a, float b, float t)
        {
            float delta = ((b - a) % 360f + 540f) % 360f - 180f;
            return a + delta * t;
        }
    }
}
