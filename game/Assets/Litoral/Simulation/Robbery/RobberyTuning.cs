namespace Litoral.Simulation.Robbery
{
    /// <summary>Números del golpe chico (vienen de un asset de datos, no del código).</summary>
    public sealed class RobberyTuning
    {
        public float InteractDistance;
        /// <summary>Si el ladrón se mueve más rápido que esto, la acción con barra se cancela (m/s).</summary>
        public float CancelSpeed;
        public float PanelTamperSeconds;
        public float AlarmCountdownSeconds;
        /// <summary>Segundos que tiene el ladrón para apuntar al empleado antes de que avise.</summary>
        public float EmployeeReactionSeconds;
        public float AimControlDistance;
        public float AimControlConeDegrees;
        public float RegisterOpenSeconds;
        public int RegisterCash;
        /// <summary>Segundos entre el aviso y la llegada del policía.</summary>
        public float PoliceResponseSeconds;
        public float ArrestDistance;
        public float ArrestSeconds;
        /// <summary>Distancia a la puerta a partir de la cual el ladrón con botín se escapó...</summary>
        public float EscapeDistance;
        /// <summary>...siempre que el policía esté más lejos que esto.</summary>
        public float LoseDistance;
    }
}