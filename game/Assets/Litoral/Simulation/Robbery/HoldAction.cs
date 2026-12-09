namespace Litoral.Simulation.Robbery
{
    /// <summary>
    /// Acción de mantener una tecla con barra (patrón Iniciar → Completar / Cancelar):
    /// avanza mientras se mantiene y se puede; si se suelta o se deja de poder, se cancela y vuelve a cero.
    /// </summary>
    public sealed class HoldAction
    {
        public HoldAction(float duration)
        {
            Duration = duration;
        }

        public float Duration { get; }
        public float Elapsed { get; private set; }
        public bool Active { get; private set; }
        public bool Done { get; private set; }

        /// <summary>Avance de 0 a 1.</summary>
        public float Progress => Duration <= 0f ? 1f : Elapsed / Duration;

        /// <summary>Copia del servidor (F2): el cliente muestra el avance que decidió el servidor.</summary>
        public void Restore(float elapsed, bool active, bool done)
        {
            Elapsed = elapsed;
            Active = active;
            Done = done;
        }

        public HoldResult Tick(bool holding, bool allowed, float deltaTime)
        {
            if (Done) return HoldResult.Idle;
            if (!holding || !allowed)
            {
                bool wasActive = Active;
                Active = false;
                Elapsed = 0f;
                return wasActive ? HoldResult.Cancelled : HoldResult.Idle;
            }

            Active = true;
            Elapsed += deltaTime;
            if (Elapsed < Duration) return HoldResult.InProgress;
            Elapsed = Duration;
            Active = false;
            Done = true;
            return HoldResult.Completed;
        }
    }
}