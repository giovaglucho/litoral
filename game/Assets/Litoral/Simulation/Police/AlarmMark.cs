using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte B: una marca de alarma en el mapa de la policía (GDD §5, "la búsqueda"). Dice la zona, no la dirección
    /// exacta: un círculo que contiene el lugar, sin estar centrado en él.
    /// </summary>
    public struct AlarmMark
    {
        public ushort Id;
        /// <summary>Centro del círculo (corrido del lugar real).</summary>
        public Vec3 Center;
        public float Radius;
        /// <summary>Qué sonó ("el kiosco").</summary>
        public string Place;
        /// <summary>Segundos del servidor en que sonó.</summary>
        public double Time;
    }
}
