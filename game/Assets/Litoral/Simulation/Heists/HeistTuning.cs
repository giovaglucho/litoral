namespace Litoral.Simulation.Heists
{
    /// <summary>Números de los golpes chicos (vienen de un asset de datos, no del código).</summary>
    public sealed class HeistTuning
    {
        public float InteractDistance;
        /// <summary>Si el ladrón se mueve más rápido que esto, la acción con barra se cancela (m/s).</summary>
        public float CancelSpeed;
        public float AimControlDistance;
        public float AimControlConeDegrees;
        /// <summary>Segundos que tiene el ladrón para apuntar a un empleado antes de que apriete el botón de pánico.</summary>
        public float EmployeeReactionSeconds;
        /// <summary>Distancia para pedirle la llave al encargado.</summary>
        public float KeyAskDistance;
        public float CustomerFleeSpeed;
        /// <summary>Segundos que el cliente se queda duro antes de salir corriendo (se lo puede frenar apuntándole).</summary>
        public float CustomerFreezeSeconds;
        public float AlarmCountdownSeconds;
        /// <summary>Segundos entre romper el panel y que un vecino avise a la policía.</summary>
        public float NeighborCallSeconds;
        /// <summary>Segundos entre el aviso y la llegada del policía.</summary>
        public float PoliceResponseSeconds;
        public float ArrestDistance;
        public float ArrestSeconds;
        /// <summary>Distancia a la puerta a partir de la cual el ladrón se escapó...</summary>
        public float EscapeDistance;
        /// <summary>...siempre que el policía esté más lejos que esto.</summary>
        public float LoseDistance;
        /// <summary>Segundos hasta que el local vuelve a abrir después de un golpe.</summary>
        public float ReopenSeconds;

        // Tiempo de cada acción (s)
        public float PanelTamperSeconds;
        public float PanelSmashSeconds;
        public float DoorForceSeconds;
        public float DoorPickSeconds;
        public float DoorOpenSeconds;
        public float RegisterSeconds;
        public float CaseSmashSeconds;
        public float CasePickSeconds;
        public float CabinetSeconds;
        public float SafeKeySeconds;
        public float AskKeySeconds;

        public float Duration(HeistAction action)
        {
            switch (action)
            {
                case HeistAction.TamperPanel: return PanelTamperSeconds;
                case HeistAction.SmashPanel: return PanelSmashSeconds;
                case HeistAction.ForceDoor: return DoorForceSeconds;
                case HeistAction.PickDoor: return DoorPickSeconds;
                case HeistAction.OpenDoor: return DoorOpenSeconds;
                case HeistAction.OpenRegister: return RegisterSeconds;
                case HeistAction.SmashCase: return CaseSmashSeconds;
                case HeistAction.PickCase: return CasePickSeconds;
                case HeistAction.SearchCabinet: return CabinetSeconds;
                case HeistAction.OpenSafeWithKey: return SafeKeySeconds;
                case HeistAction.AskForKey: return AskKeySeconds;
                default: return 0f;
            }
        }
    }
}
