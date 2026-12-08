using System.Collections.Generic;
using UnityEngine;

namespace Litoral.Client.Cameras
{
    /// <summary>
    /// Volumen de un interior (el kiosco, el banco): adentro, la cámara se acerca y se corre menos al hombro para
    /// entrar en pasillos y salones (MB.2). Es una caja en los ejes del objeto; la arman los generadores de escena.
    /// </summary>
    public sealed class InteriorVolume : MonoBehaviour
    {
        private static readonly List<InteriorVolume> All = new List<InteriorVolume>();

        [Tooltip("Centro de la caja, en los ejes del objeto")] public Vector3 Center;
        [Tooltip("Medidas de la caja (m)")] public Vector3 Size = Vector3.one;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world) - Center;
            Vector3 half = Size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        /// <summary>¿El punto está adentro de algún interior?</summary>
        public static bool AnyContains(Vector3 world)
        {
            foreach (InteriorVolume volume in All)
            {
                if (volume.Contains(world)) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(Center, Size);
        }
    }
}
