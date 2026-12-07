using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Resuelve los choques del personaje con la física de Unity (CharacterController).
    /// El cuerpo físico va siempre en la posición de la simulación; el modelo visible va aparte, interpolado.
    /// </summary>
    public sealed class UnityCharacterCollision : ICharacterCollision
    {
        private readonly CharacterController controller;
        private readonly Collider[] overlaps = new Collider[16];

        public UnityCharacterCollision(CharacterController controller)
        {
            this.controller = controller;
        }

        public CharacterController Controller => controller;

        public CollisionResult Move(Vec3 from, Vec3 displacement, float height)
        {
            SetHeight(height);
            Transform body = controller.transform;
            Vector3 start = from.ToUnity();
            if ((body.position - start).sqrMagnitude > 1e-6f) Teleport(start);

            CollisionFlags flags = controller.Move(displacement.ToUnity());
            bool grounded = (flags & CollisionFlags.Below) != 0;
            bool hitCeiling = (flags & CollisionFlags.Above) != 0;
            return new CollisionResult(body.position.ToSimulation(), grounded, hitCeiling);
        }

        public bool HasRoom(Vec3 feet, float height)
        {
            float radius = controller.radius * 0.95f;
            Vector3 position = feet.ToUnity();
            Vector3 bottom = position + Vector3.up * (controller.radius + controller.stepOffset);
            Vector3 top = position + Vector3.up * (height - controller.radius);
            if (top.y < bottom.y) return true;

            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (overlaps[i] != controller) return false;
            }
            return true;
        }

        public void Teleport(Vector3 position)
        {
            controller.enabled = false;
            controller.transform.position = position;
            controller.enabled = true;
        }

        private void SetHeight(float height)
        {
            if (Mathf.Approximately(controller.height, height)) return;
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f + controller.skinWidth, 0f);
        }
    }
}
