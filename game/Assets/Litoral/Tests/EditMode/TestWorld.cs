using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Tests
{
    /// <summary>
    /// Mundo de prueba: piso plano en Y = 0 y, opcionalmente, un techo bajo en una zona (X &gt; CeilingStartX).
    /// </summary>
    public sealed class TestWorld : ICharacterCollision
    {
        public float? CeilingHeight;
        public float CeilingStartX = float.NegativeInfinity;

        public CollisionResult Move(Vec3 from, Vec3 displacement, float height)
        {
            Vec3 to = from + displacement;
            bool grounded = false;
            bool hitCeiling = false;

            if (to.Y <= 0f)
            {
                to = to.WithY(0f);
                grounded = true;
            }

            if (CeilingHeight.HasValue && to.X > CeilingStartX && to.Y + height > CeilingHeight.Value)
            {
                to = to.WithY(MathF.Max(0f, CeilingHeight.Value - height));
                hitCeiling = true;
            }

            return new CollisionResult(to, grounded, hitCeiling);
        }

        public bool HasRoom(Vec3 feet, float height) =>
            !CeilingHeight.HasValue || feet.X <= CeilingStartX || feet.Y + height <= CeilingHeight.Value;
    }
}
