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
        /// <summary>Distancia a la puerta a partir de la cual el ladrón se escapó (si ningún policía lo persigue).</summary>
        public float EscapeDistance;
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
        /// <summary>Segundos para pasar cada objeto de un mueble a la mochila (de a uno, en fila).</summary>
        public float TakeItemSeconds;
        /// <summary>Segundos para revelar cada cosa tapada de un mueble recién abierto.</summary>
        public float RevealItemSeconds;
        public float SafeKeySeconds;
        public float AskKeySeconds;

        /// <summary>
        /// Cuánto tardan las ganzúas (abrir la puerta y las vitrinas sin romper): 1 sin el juego de ganzúas del mercado negro,
        /// 0,7 con él (30 % más rápido).
        /// </summary>
        public float PickTimeFactor = 1f;

        public float Duration(HeistAction action)
        {
            switch (action)
            {
                case HeistAction.TamperPanel: return PanelTamperSeconds;
                case HeistAction.SmashPanel: return PanelSmashSeconds;
                case HeistAction.ForceDoor: return DoorForceSeconds;
                case HeistAction.PickDoor: return DoorPickSeconds * PickFactor;
                case HeistAction.OpenDoor: return DoorOpenSeconds;
                case HeistAction.OpenRegister: return RegisterSeconds;
                case HeistAction.SmashCase: return CaseSmashSeconds;
                case HeistAction.PickCase: return CasePickSeconds * PickFactor;
                case HeistAction.SearchCabinet: return CabinetSeconds;
                case HeistAction.OpenSafeWithKey: return SafeKeySeconds;
                case HeistAction.AskForKey: return AskKeySeconds;
                default: return 0f;
            }
        }

        private float PickFactor => PickTimeFactor > 0f ? PickTimeFactor : 1f;
    }
}
