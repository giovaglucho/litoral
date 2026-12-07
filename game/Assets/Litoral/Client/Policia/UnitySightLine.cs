using Litoral.Client.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>Línea de vista con la física de Unity: tapan las paredes y los edificios, no las personas.</summary>
    public sealed class UnitySightLine : ISightLine
    {
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public bool IsClear(Vec3 from, Vec3 to)
        {
            Vector3 a = from.ToUnity();
            Vector3 b = to.ToUnity();
            Vector3 direction = b - a;
            float distance = direction.magnitude;
            if (distance < 1e-3f) return true;
            int count = Physics.RaycastNonAlloc(a, direction / distance, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider is CharacterController) continue;
                return false;
            }
            return true;
        }

        public bool IsWalkable(Vec3 from, Vec3 to)
        {
            // Un cuerpo (no un rayo): se prueba a la altura de las rodillas y del pecho.
            Vector3 a = from.ToUnity();
            Vector3 b = to.ToUnity();
            Vector3 direction = b - a;
            direction.y = 0f;
            float distance = direction.magnitude;
            if (distance < 1e-3f) return true;
            direction /= distance;
            foreach (float height in Heights)
            {
                Vector3 start = a + Vector3.up * height;
                int count = Physics.SphereCastNonAlloc(start, Radius, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (hits[i].collider is CharacterController) continue;
                    if (hits[i].distance <= 0f) continue; // ya estaba tocando algo al arrancar (el cordón de la vereda)
                    return false;
                }
            }
            return true;
        }

        private const float Radius = 0.26f; // menos que el cuerpo (0,3): si arrancara metida en la pared, la pared no contaría
        private static readonly float[] Heights = { 0.75f, 1.4f };
    }
}
