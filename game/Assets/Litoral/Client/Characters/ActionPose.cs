using UnityEngine;

namespace Litoral.Client.Characters
{
    /// <summary>
    /// Pone la pose de una acción en el Animator de un personaje (MB.3). Una pose corta (el golpe) se sostiene un mínimo
    /// para que la animación llegue a verse aunque la acción dure menos.
    /// </summary>
    public sealed class ActionPose
    {
        public const string Parameter = "Accion";
        private static readonly int ParameterId = Animator.StringToHash(Parameter);

        private readonly Animator animator;
        private readonly float strikeHoldSeconds;
        private ActionPoseKind current;
        private float since;

        public ActionPose(Animator animator, float strikeHoldSeconds)
        {
            this.animator = animator;
            this.strikeHoldSeconds = strikeHoldSeconds;
        }

        public ActionPoseKind Current => current;

        public void Set(ActionPoseKind wanted)
        {
            if (animator == null) return;
            if (wanted != current)
            {
                bool holding = current == ActionPoseKind.Strike && Time.time - since < strikeHoldSeconds;
                if (holding && wanted == ActionPoseKind.None) return;
                current = wanted;
                since = Time.time;
            }
            animator.SetInteger(ParameterId, (int)current);
        }
    }
}
