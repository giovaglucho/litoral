using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Roles
{
    /// <summary>
    /// Rol de un jugador según el GDD §4:
    /// entra a la Ciudad como vecino (o como ladrón si ya trae el pasamontañas puesto);
    /// ponerse el pasamontañas en la Ciudad lo hace ladrón; sacárselo no alcanza: deja de serlo solo saliendo.
    /// Ponerse o sacarse el pasamontañas es una acción de mantener (Iniciar → Completar / Cancelar).
    /// </summary>
    public sealed class PlayerRole
    {
        private readonly RoleTuning tuning;
        private HoldAction maskAction;

        public PlayerRole(RoleTuning tuning, bool inCity, bool maskOn = false)
        {
            this.tuning = tuning;
            MaskOn = maskOn;
            InCity = inCity;
            Role = inCity ? (maskOn ? CityRole.Robber : CityRole.Neighbor) : CityRole.None;
        }

        public CityRole Role { get; private set; }
        public bool InCity { get; private set; }
        public bool MaskOn { get; private set; }

        /// <summary>Hay una acción de pasamontañas en curso.</summary>
        public bool MaskInProgress => maskAction != null && maskAction.Active;

        /// <summary>Avance de 0 a 1 de la acción en curso.</summary>
        public float MaskProgress => maskAction?.Progress ?? 0f;

        public bool IsRobber => Role == CityRole.Robber;

        public bool IsPolice => Role == CityRole.Police;

        /// <summary>En red: toma el rol que decidió el servidor (corta cualquier acción de pasamontañas en curso).</summary>
        public void Restore(bool inCity, bool maskOn, bool robber, bool police = false)
        {
            InCity = inCity;
            MaskOn = maskOn;
            Role = !inCity ? CityRole.None : robber ? CityRole.Robber : police ? CityRole.Police : CityRole.Neighbor;
            maskAction = null;
        }

        /// <summary>F3 parte B: se anota de policía. Solo un vecino (a cara descubierta, en la Ciudad).</summary>
        public RoleEvent BecomePolice()
        {
            if (Role != CityRole.Neighbor || MaskOn) return RoleEvent.None;
            Role = CityRole.Police;
            maskAction = null;
            return RoleEvent.BecamePolice;
        }

        /// <summary>F3 parte B: termina el turno en la comisaría y vuelve a ser vecino.</summary>
        public RoleEvent EndPolice()
        {
            if (Role != CityRole.Police) return RoleEvent.None;
            Role = CityRole.Neighbor;
            return RoleEvent.PoliceShiftEnded;
        }

        /// <summary>Robar locales, casas, etc.: solo el ladrón.</summary>
        public bool CanRob => Role == CityRole.Robber;

        /// <summary>Vender botín: solo el ladrón (en la Ciudad) o cualquiera en el Cordón.</summary>
        public bool CanSellLoot => Role == CityRole.Robber || Role == CityRole.None;

        /// <summary>Usar armas: el vecino no puede; en el Cordón cualquiera.</summary>
        public bool CanUseWeapons => Role != CityRole.Neighbor;

        /// <summary>Abrir la cuenta del banco: solo como vecino.</summary>
        public bool CanOpenBankAccount => Role == CityRole.Neighbor;

        /// <summary>La policía solo puede dañar a los ladrones.</summary>
        public bool PoliceMayHarm => Role == CityRole.Robber;

        /// <summary>Desconectarse siendo ladrón equivale a caer.</summary>
        public bool DisconnectCountsAsFall => Role == CityRole.Robber;

        public RoleEvent EnterCity()
        {
            if (InCity) return RoleEvent.None;
            InCity = true;
            Role = MaskOn ? CityRole.Robber : CityRole.Neighbor;
            return Role == CityRole.Robber ? RoleEvent.BecameRobber : RoleEvent.BecameNeighbor;
        }

        public RoleEvent LeaveCity()
        {
            if (!InCity) return RoleEvent.None;
            InCity = false;
            Role = CityRole.None;
            return RoleEvent.RoleCleared;
        }

        /// <summary>
        /// Un paso de la simulación. <paramref name="holdingMaskKey"/>: la tecla del pasamontañas está apretada;
        /// <paramref name="speed"/>: velocidad del personaje (moverse rápido cancela).
        /// Para volver a empezar hay que soltar la tecla.
        /// </summary>
        public RoleEvent Tick(bool holdingMaskKey, float speed, float deltaTime)
        {
            if (Role == CityRole.Police) holdingMaskKey = false; // de turno no hay pasamontañas
            if (!holdingMaskKey)
            {
                bool wasActive = MaskInProgress;
                maskAction = null;
                return wasActive ? RoleEvent.MaskCancelled : RoleEvent.None;
            }

            if (maskAction == null) maskAction = new HoldAction(MaskOn ? tuning.MaskOffSeconds : tuning.MaskOnSeconds);
            if (maskAction.Done) return RoleEvent.None;
            bool starting = !maskAction.Active;

            switch (maskAction.Tick(true, speed <= tuning.CancelSpeed, deltaTime))
            {
                case HoldResult.Completed:
                    return ToggleMask();
                case HoldResult.Cancelled:
                    return RoleEvent.MaskCancelled;
                case HoldResult.InProgress:
                    return starting ? RoleEvent.MaskStarted : RoleEvent.None;
                default:
                    return RoleEvent.None;
            }
        }

        private RoleEvent ToggleMask()
        {
            MaskOn = !MaskOn;
            if (!MaskOn) return RoleEvent.MaskOff;
            if (InCity && Role != CityRole.Robber)
            {
                Role = CityRole.Robber;
                return RoleEvent.BecameRobber;
            }
            return RoleEvent.MaskOn;
        }
    }
}
