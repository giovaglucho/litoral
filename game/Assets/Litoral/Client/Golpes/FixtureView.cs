using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Cómo se ve un mueble o una puerta del golpe: una pieza que se desliza o gira al abrirse (cajón, puerta,
    /// hoja de la caja fuerte), un vidrio que desaparece al romperse y un contenido que se vacía.
    /// La simulación decide; esto solo dibuja.
    /// </summary>
    public sealed class FixtureView : MonoBehaviour
    {
        public Transform Moving;
        public Vector3 OpenOffset;
        public Vector3 OpenEuler;
        /// <summary>Vidrio que se rompe (vitrinas).</summary>
        public GameObject Glass;
        /// <summary>Lo que hay adentro (desaparece al sacarlo).</summary>
        public GameObject Contents;
        /// <summary>Lo que bloquea el paso cerrado (puertas).</summary>
        public Collider Blocker;

        private Vector3 closedPosition;
        private Quaternion closedRotation;
        private bool stored;

        /// <summary>0 = cerrado, 1 = abierto; la acción en curso lo entreabre un poco.</summary>
        public float Openness { get; set; }
        public bool Emptied { get; set; }
        public bool Smashed { get; set; }

        private void Awake() => Store();

        private void Store()
        {
            if (stored || Moving == null) return;
            closedPosition = Moving.localPosition;
            closedRotation = Moving.localRotation;
            stored = true;
        }

        public void ResetView()
        {
            Openness = 0f;
            Emptied = false;
            Smashed = false;
            if (Moving != null && stored)
            {
                Moving.localPosition = closedPosition;
                Moving.localRotation = closedRotation;
            }
            Apply();
        }

        private void Update()
        {
            Store();
            if (Moving != null)
            {
                float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
                Moving.localPosition = Vector3.Lerp(Moving.localPosition, closedPosition + OpenOffset * Openness, k);
                Moving.localRotation = Quaternion.Slerp(Moving.localRotation,
                    closedRotation * Quaternion.Euler(OpenEuler * Openness), k);
            }
            Apply();
        }

        private void Apply()
        {
            if (Glass != null && Glass.activeSelf == Smashed) Glass.SetActive(!Smashed);
            if (Contents != null && Contents.activeSelf == Emptied) Contents.SetActive(!Emptied);
            if (Blocker != null && Blocker.enabled == Openness > 0.5f) Blocker.enabled = Openness <= 0.5f;
        }
    }
}
