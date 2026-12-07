using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// Choques del cuerpo de un personaje con el mundo. La simulación decide cuánto quiere moverse;
    /// quien implementa esto (la física del motor, o un mundo de prueba) resuelve contra qué choca.
    /// </summary>
    public interface ICharacterCollision
    {
        /// <summary>Intenta mover el cuerpo (cápsula de altura <paramref name="height"/>, con los pies en <paramref name="from"/>).</summary>
        CollisionResult Move(Vec3 from, Vec3 displacement, float height);

        /// <summary>¿Hay lugar para pararse (altura <paramref name="height"/>) con los pies en <paramref name="feet"/>?</summary>
        bool HasRoom(Vec3 feet, float height);
    }
}
