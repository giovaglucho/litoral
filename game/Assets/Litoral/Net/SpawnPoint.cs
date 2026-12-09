using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>Dónde aparece un jugador y hacia dónde mira.</summary>
    public readonly struct SpawnPoint
    {
        public SpawnPoint(Vec3 position, float yaw)
        {
            Position = position;
            Yaw = yaw;
        }

        public Vec3 Position { get; }
        public float Yaw { get; }
    }
}
