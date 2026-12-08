using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// Estado de la policía IA de la Ciudad: los policías (en la calle o en la comisaría), el aviso en curso
    /// y el arresto que se está haciendo. Lo avanza <see cref="PoliceSystem"/>.
    /// </summary>
    public sealed class PoliceForce
    {
        public readonly PoliceOfficer[] Officers;
        public readonly List<PoliceEvent> Events = new List<PoliceEvent>();
        public readonly Random Random;
        /// <summary>Puerta de la comisaría: de ahí salen y ahí vuelven.</summary>
        public readonly Vec3 Station;

        /// <summary>Hay un aviso (golpe denunciado) que todavía nadie atendió o que se está atendiendo.</summary>
        public bool IncidentOpen;
        public Vec3 IncidentPosition;
        /// <summary>Lo que falta para que el aviso llegue por radio.</summary>
        public float IncidentDelay;
        /// <summary>Alguien ya llegó al lugar del aviso.</summary>
        public bool IncidentReached;
        /// <summary>Estimación de cuánto falta para que llegue el primero (segundos).</summary>
        public float Eta;

        public float ArrestProgress;
        /// <summary>El ladrón tiene un golpe denunciado encima (para cuando la patrulla no persigue a cualquiera).</summary>
        public bool RobberWanted;
        /// <summary>El ladrón está rendido o en el piso (lo pone quien maneja al jugador): quien lo vea va directo a esposarlo.</summary>
        public bool RobberHelpless;
        /// <summary>Alguien lo persigue o lo busca.</summary>
        public bool Hunting;
        /// <summary>Cerco: dónde corta el Paso un policía y cuánto le falta (segundos; 0 = no hay cerco).</summary>
        public Vec3 BlockadePoint;
        public float BlockadeTimer;
        public bool BlockadeActive => BlockadeTimer > 0f;
        /// <summary>Hay que armar el cerco en el próximo tick (la denuncia llega fuera del tick).</summary>
        public bool BlockadeRequested;
        /// <summary>Hacia dónde mira el del cerco: hacia la Ciudad (del Paso a la comisaría).</summary>
        public float BlockadeYaw;

        public PoliceForce(int officers, Vec3 station, int seed = 1)
        {
            Officers = new PoliceOfficer[officers];
            for (int i = 0; i < officers; i++) Officers[i] = new PoliceOfficer();
            Station = station;
            Random = new Random(seed);
        }

        public bool AnyChasing
        {
            get
            {
                foreach (PoliceOfficer officer in Officers)
                {
                    if (officer.Mode == OfficerMode.Chase) return true;
                }
                return false;
            }
        }
    }
}
