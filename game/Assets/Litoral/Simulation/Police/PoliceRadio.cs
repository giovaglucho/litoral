using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte B: lo que ve la policía en su mapa: las marcas de alarma (duran un rato) y el registro de lo que pasó en
    /// la Ciudad (alarmas; las caídas y los arrestos llegan en la parte C). Si no hay policías, las marcas quedan igual
    /// para el que entre.
    /// </summary>
    public sealed class PoliceRadio
    {
        /// <summary>Lo que entra en el registro (los más viejos se van).</summary>
        public const int LogSize = 12;

        private readonly List<AlarmMark> marks = new List<AlarmMark>();
        private readonly List<(double time, string text)> log = new List<(double, string)>();
        private ushort nextId = 1;

        public IReadOnlyList<AlarmMark> Marks => marks;
        public IReadOnlyList<(double time, string text)> Log => log;

        /// <summary>Cambia cada vez que se agrega o se va algo (para mandarlo solo cuando cambió).</summary>
        public int Version { get; private set; }

        /// <summary>
        /// Suena una alarma en <paramref name="place"/>: marca un círculo de radio <paramref name="radius"/> que lo contiene,
        /// corrido al azar (con <paramref name="random"/>, de 0 a 1) para que no diga la dirección.
        /// </summary>
        public AlarmMark Alarm(Vec3 place, string placeName, float radius, double time, float randomAngle, float randomDistance)
        {
            float angle = randomAngle * 2f * MathF.PI;
            float distance = randomDistance * radius * 0.6f;
            var mark = new AlarmMark
            {
                Id = nextId++,
                Center = new Vec3(place.X + MathF.Cos(angle) * distance, place.Y, place.Z + MathF.Sin(angle) * distance),
                Radius = radius,
                Place = placeName,
                Time = time,
            };
            marks.Add(mark);
            Note(time, $"Alarma: {placeName}");
            return mark;
        }

        /// <summary>Anota algo en el registro.</summary>
        public void Note(double time, string text)
        {
            log.Add((time, text));
            while (log.Count > LogSize) log.RemoveAt(0);
            Version++;
        }

        /// <summary>Saca las marcas más viejas que <paramref name="minutes"/>.</summary>
        public void Expire(double now, float minutes)
        {
            int removed = marks.RemoveAll(m => now - m.Time > minutes * 60.0);
            if (removed > 0) Version++;
        }
    }
}
