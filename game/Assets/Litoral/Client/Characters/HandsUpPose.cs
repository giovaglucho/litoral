using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>Sube o baja los brazos (capa "Brazos" del Animator) con una transición suave.</summary>
    public sealed class HandsUpPose : MonoBehaviour
    {
        private const string LayerName = "Brazos";

        [SerializeField] private Animator animator;
        [SerializeField] private float speed = 4f;

        private int layer = -1;
        private float weight;

        public bool Raised { get; set; }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            layer = animator.GetLayerIndex(LayerName);
        }

        private void Update()
        {
            if (layer < 0) return;
            weight = Mathf.MoveTowards(weight, Raised ? 1f : 0f, speed * Time.deltaTime);
            animator.SetLayerWeight(layer, Mathf.SmoothStep(0f, 1f, weight));
        }
    }
}