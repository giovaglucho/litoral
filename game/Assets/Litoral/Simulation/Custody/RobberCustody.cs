using System.Collections.Generic;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Custody
{
    /// <summary>Estado de un jugador frente a la ley: vida, rendición, derribo, parte y reaparición.</summary>
    public sealed class RobberCustody
    {
        public RobberCustody(CustodyTuning tuning)
        {
            Health = tuning.MaxHealth;
        }

        public CustodyStatus Status { get; internal set; } = CustodyStatus.Free;
        public float Health { get; internal set; }

        /// <summary>Segundos que le quedan en el piso.</summary>
        public float DownedTimer { get; internal set; }

        /// <summary>Se rindió estando en el piso (sigue en el piso, pero ya no cae).</summary>
        public bool SurrenderedOnFloor { get; internal set; }

        /// <summary>El parte del último arresto o caída (mientras está esposado o caído).</summary>
        public ArrestReport Report { get; internal set; }

        /// <summary>Segundos desde que empezó el parte.</summary>
        public float ReportTimer { get; internal set; }

        /// <summary>Lugar elegido para reaparecer (nulo mientras no eligió).</summary>
        public RespawnPlace? Choice { get; internal set; }

        /// <summary>Segundos que faltan para reaparecer (una vez elegido).</summary>
        public float RespawnTimer { get; internal set; }

        /// <summary>F3 parte C: esposado esperando la entrega: cómo cayó (para el parte), si conserva el equipo y cuánto falta.</summary>
        public ArrestReason DetainReason { get; internal set; }
        public bool DetainKeepsEquipment { get; internal set; }
        public float HandoverTimer { get; internal set; }

        /// <summary>Tiene una base propia (todavía no: llegan en H7).</summary>
        public bool HasBase;

        internal HoldAction Hold;

        /// <summary>Hay una acción de mantener en curso (rendirse o bajar las manos).</summary>
        public bool HoldInProgress => Hold != null && Hold.Active;

        public float HoldProgress => Hold?.Progress ?? 0f;

        /// <summary>No puede moverse por su cuenta.</summary>
        public bool Immobile => Status != CustodyStatus.Free;

        /// <summary>Rendido o en el piso: la policía lo puede esposar (y no lo daña si está rendido).</summary>
        public bool Helpless => Status == CustodyStatus.Surrendered || Status == CustodyStatus.Downed;

        /// <summary>F3 parte C: esposado, esperando que lo entreguen.</summary>
        public bool Detained => Status == CustodyStatus.Detained;

        /// <summary>Está viendo el parte.</summary>
        public bool InReport => Status == CustodyStatus.Cuffed || Status == CustodyStatus.Fallen;

        /// <summary>Puede elegir dónde reaparecer.</summary>
        public bool CanChoose => InReport && Choice == null;

        public readonly List<CustodyEvent> Events = new List<CustodyEvent>();
    }
}
