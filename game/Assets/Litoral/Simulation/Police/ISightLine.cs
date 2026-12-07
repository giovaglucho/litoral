using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// Si se ve de un punto a otro (paredes y edificios tapan; las personas no). La implementa el cliente
    /// con el motor de física; en los tests, un mundo de prueba.
    /// </summary>
    public interface ISightLine
    {
        bool IsClear(Vec3 from, Vec3 to);

        /// <summary>Si una persona puede ir caminando en línea recta de un punto (a nivel del piso) al otro.</summary>
        bool IsWalkable(Vec3 from, Vec3 to);
    }
}
