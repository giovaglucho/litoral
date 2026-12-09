using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>
    /// Cómo se ve un mueble o una puerta del golpe: una pieza que se desliza o gira al abrirse (cajón, puerta,
    /// hoja de la caja fuerte), un vidrio que estalla en pedazos al romperse y un contenido que se vacía.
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
        private readonly GlassShatter shatter = new GlassShatter();

        /// <summary>0 = cerrado, 1 = abierto; la acción en curso lo entreabre un poco.</summary>
        public float Openness { get; set; }
        public bool Emptied { get; set; }
        public bool Smashed { get; set; }

        private void Awake()
        {
            Store();
            // F2 parte C: lo que gira o se desliza (puertas de muebles, cajones, manijas) no choca: al abrirse empujaría al
            // personaje, y en red eso pasa distinto en el servidor y en la ventana (y lo deja trabado). Solo frena la hoja
            // de la puerta de servicio mientras está cerrada (Blocker).
            if (Moving == null) return;
            foreach (Collider part in Moving.GetComponentsInChildren<Collider>(true))
            {
                if (part != Blocker) part.enabled = false;
            }
        }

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
            shatter.Clear();
            if (Glass != null) Glass.SetActive(true);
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
            shatter.Update(Time.deltaTime);
        }

        private void Apply()
        {
            // MB.3: el vidrio estalla en pedazos (lejos de quien golpea: la cámara está detrás del ladrón).
            if (Glass != null && Smashed && Glass.activeSelf && !shatter.Active)
            {
                Vector3 from = Camera.main != null ? Camera.main.transform.position : transform.position - transform.forward;
                shatter.Shatter(Glass, from, name.GetHashCode() ^ Time.frameCount);
            }
            if (Glass != null && Glass.activeSelf == Smashed) Glass.SetActive(!Smashed);
            if (Contents != null && Contents.activeSelf == Emptied) Contents.SetActive(!Emptied);
            if (Blocker != null && Blocker.enabled == Openness > 0.5f) Blocker.enabled = Openness <= 0.5f;
        }
    }
}
