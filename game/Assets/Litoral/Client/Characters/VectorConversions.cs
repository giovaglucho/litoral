using Litoral.Simulation.Mathematics;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>Pasa vectores entre la simulación y Unity.</summary>
    public static class VectorConversions
    {
        public static Vector3 ToUnity(this Vec3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Vec3 ToSimulation(this Vector3 v) => new Vec3(v.x, v.y, v.z);
    }
}
