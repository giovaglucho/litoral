using UnityEngine;

namespace Litoral.Client.Pruebas
{
    /// <summary>
    /// Prueba H1.1 (descartable): desplaza las texturas del agua para que el río se mueva.
    /// </summary>
    public sealed class WaterScroller : MonoBehaviour
    {
        [SerializeField] private Vector2 speed = new Vector2(0.004f, 0.012f);

        private Material material;

        private void Start()
        {
            material = GetComponent<Renderer>().sharedMaterial;
        }

        private void Update()
        {
            material.SetTextureOffset("_BaseMap", speed * Time.time);
        }
    }
}
