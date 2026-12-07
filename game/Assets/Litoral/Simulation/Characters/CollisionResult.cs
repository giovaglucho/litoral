using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Characters
{
    /// <summary>Resultado de mover el cuerpo de un personaje contra el mundo.</summary>
    public readonly struct CollisionResult
    {
        public readonly Vec3 Position;
        public readonly bool Grounded;
        public readonly bool HitCeiling;

        public CollisionResult(Vec3 position, bool grounded, bool hitCeiling)
        {
            Position = position;
            Grounded = grounded;
            HitCeiling = hitCeiling;
        }
    }
}
