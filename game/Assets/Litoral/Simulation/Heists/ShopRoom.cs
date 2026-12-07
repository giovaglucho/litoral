using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    /// <summary>Un ambiente del local (caja alineada a los ejes): salón, depósito...</summary>
    public sealed class ShopRoom
    {
        public ShopRoom(string name, Vec3 min, Vec3 max)
        {
            Name = name;
            Min = new Vec3(System.MathF.Min(min.X, max.X), System.MathF.Min(min.Y, max.Y), System.MathF.Min(min.Z, max.Z));
            Max = new Vec3(System.MathF.Max(min.X, max.X), System.MathF.Max(min.Y, max.Y), System.MathF.Max(min.Z, max.Z));
        }

        public string Name { get; }
        public Vec3 Min { get; }
        public Vec3 Max { get; }

        public bool Contains(Vec3 p) =>
            p.X >= Min.X && p.X <= Max.X && p.Z >= Min.Z && p.Z <= Max.Z &&
            p.Y >= Min.Y - 0.5f && p.Y <= Max.Y;
    }
}
