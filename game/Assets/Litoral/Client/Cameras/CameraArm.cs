using UnityEngine;

namespace Litoral.Client.Cameras
{
    /// <summary>
    /// Dónde puede ir la cámara al hombro (MB.2): la misma cuenta la usan la cámara del juego y la auditoría del
    /// mapa (tools/auditar-mapa.ps1), así lo que se mide es lo que se ve.
    /// </summary>
    public static class CameraArm
    {
        /// <summary>
        /// Dirección (normalizada) y largo libre del brazo desde el punto que sigue la cámara. Respeta la altura
        /// mínima sobre los pies y frena contra lo que está en <paramref name="mask"/>.
        /// </summary>
        public static float Solve(Vector3 pivot, float feetY, Quaternion rotation, float length, float sideOffset,
            float minHeightAboveFeet, float radius, int mask, Collider ignore, RaycastHit[] buffer, out Vector3 direction)
        {
            Vector3 path = rotation * new Vector3(sideOffset, 0f, -length);
            float pathLength = path.magnitude;
            direction = pathLength > 1e-4f ? path / pathLength : rotation * Vector3.back;
            float allowed = pathLength;
            if (direction.y < -1e-4f)
            {
                float drop = pivot.y - (feetY + minHeightAboveFeet);
                allowed = Mathf.Min(allowed, Mathf.Max(0f, drop / -direction.y));
            }
            return Mathf.Min(allowed, FreeDistance(pivot, direction, allowed, radius, mask, ignore, buffer));
        }

        /// <summary>Hasta dónde se puede ir por esa línea sin chocar con algo de la máscara.</summary>
        public static float FreeDistance(Vector3 from, Vector3 direction, float length, float radius, int mask,
            Collider ignore, RaycastHit[] buffer)
        {
            if (length < 1e-4f) return 0f;
            int count = Physics.SphereCastNonAlloc(from, radius, direction, buffer, length, mask, QueryTriggerInteraction.Ignore);
            float nearest = length;
            for (int i = 0; i < count; i++)
            {
                if (ignore != null && buffer[i].collider == ignore) continue;
                // distance 0 = la esfera ya arranca tocando algo (pegado a una pared): no se toma como choque.
                if (buffer[i].distance > 0f && buffer[i].distance < nearest) nearest = buffer[i].distance;
            }
            return Mathf.Max(0f, nearest - 0.05f);
        }
    }
}
