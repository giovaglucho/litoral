using Litoral.Simulation.Characters;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Roles;
using Litoral.Simulation.World;

namespace Litoral.Net
{
    /// <summary>Un jugador del lado del servidor: su personaje, su cuerpo para los choques, su rol y qué controles ya se procesaron.</summary>
    public sealed class ServerPlayer
    {
        public byte Id;
        public string Name;
        public CharacterState State;
        public ICharacterCollision Collision;

        /// <summary>F3 parte A: los choques con el mundo más los otros jugadores (envuelve a <see cref="Collision"/>).</summary>
        public CrowdCollision Crowd;

        /// <summary>F3 parte A: las fotos de este jugador del último segundo (para chocar con él donde lo veía otro).</summary>
        public readonly RemoteBuffer History = new RemoteBuffer();

        /// <summary>Dónde reaparece si se cae del mapa (el último lugar al que lo llevaron).</summary>
        public Vec3 Spawn;
        public float SpawnYaw;

        /// <summary>Vecino, ladrón o sin rol, y el pasamontañas (null si el servidor no lleva roles).</summary>
        public PlayerRole Role;
        public PassWatcher Watcher;

        /// <summary>Número del último control procesado (0 = ninguno todavía).</summary>
        public uint LastInput;

        /// <summary>Cuenta de saltos, para que los clientes lo vean saltar aunque se pierda una foto.</summary>
        public byte Jumps;

        /// <summary>Cuántos controles más puede procesar ya (se recarga con el tiempo; tope por segundo).</summary>
        public float Budget;

        /// <summary>Controles que nunca llegaron (se perdieron más que los que trae la redundancia).</summary>
        public int LostInputs;

        /// <summary>Viajes que pidió el cliente y el servidor no aceptó (lugar no permitido).</summary>
        public int RefusedTeleports;

        /// <summary>F2 parte C: la mochila vive en el servidor (plata y objetos).</summary>
        public Backpack Bag;

        /// <summary>La opción del menú que mantiene ahora (E), o -1.</summary>
        public sbyte HeldOption = -1;

        /// <summary>Pedidos de objetos que llegaron de este jugador (vuelve en cada mensaje del golpe: así sabe cuáles ya se atendieron).</summary>
        public ushort HeistRequestsSeen;

        /// <summary>F3 parte B: su turno de policía (sus cosas guardadas, lo ganado y lo pendiente).</summary>
        public readonly Litoral.Simulation.Police.PoliceDuty Duty = new Litoral.Simulation.Police.PoliceDuty();

        /// <summary>F3 parte B: la última respuesta de la mesa de entradas (cuántos pedidos van, cuál fue y cómo salió).</summary>
        public ushort PoliceRequestsSeen;
        public PoliceRequestKind LastPoliceRequest;
        public Litoral.Simulation.Police.PoliceRefusal LastPoliceRefusal;
        public int LastPolicePaid;

        /// <summary>F3 parte C: rendición, esposado y parte (lo decide el servidor; null si el servidor no lleva el arresto).</summary>
        public Litoral.Simulation.Custody.RobberCustody Custody;

        /// <summary>F3 parte C: lo que manda en su último control: mantiene X (rendirse), mantiene E sobre otro jugador, "¡rendite!".</summary>
        public bool SurrenderHeld;
        public bool ArrestHeld;
        public bool OrderPressed;

        /// <summary>F3 parte C: en qué momento del servidor veía a los demás en su último control (−1: sin dato).</summary>
        public double LastView = -1;

        /// <summary>F3 parte C: lo que está haciendo con otro (esposar, reducir, cortar), o null.</summary>
        public Litoral.Simulation.Police.ArrestHold Hold;

        /// <summary>F3 parte C: le ordenaron rendirse: quién y cuánto le queda al bono.</summary>
        public byte OrderedBy;
        public float OrderTimer;

        /// <summary>F3 parte C: el policía puede volver a gritar "¡rendite!" cuando esto llega a cero.</summary>
        public float OrderCooldown;

        /// <summary>F3 parte C: esposado esperando la entrega: quién lo esposó, si estaba con la orden de rendirse.</summary>
        public byte DetainedBy;
        public bool DetainedOrdered;

        /// <summary>F3 parte C: segundos viendo el parte (el servidor lo libera solo si la ventana no lo lleva a ningún lado).</summary>
        public float ReportAge;

        /// <summary>F3 parte C: lo último que le pasó con el arresto (viaja en su mensaje; la ventana muestra lo nuevo).</summary>
        public readonly System.Collections.Generic.List<ArrestNews> News = new System.Collections.Generic.List<ArrestNews>();
        public ushort NewsCount;

        /// <summary>F3 parte D: el saldo de su cuenta del Banco Ribereño (lo informa la ventana hasta F4).</summary>
        public int BankBalance;

        /// <summary>F3 parte D: coima de este arresto: la oferta que espera respuesta, cuánto le queda, ofertas hechas y la anterior.</summary>
        public int BribeAmount;
        public float BribeLeft;
        public int BribeOffers;
        public int BribeLast;

        /// <summary>F3 parte E: la fama de la visita (la lleva el servidor; sube por delitos) y cuántas veces subió de nivel.</summary>
        public Litoral.Simulation.Fame.FameState Fame;
        public byte LevelUps;

        /// <summary>
        /// F3 parte E: lo que le queda de visita en la Ciudad antes del rastrillaje; si está de visita (en la Ciudad y fuera
        /// del Parador, que para los roles cuenta como Ciudad); si ya lo barrió y cuántas veces.
        /// </summary>
        public float VisitLeft;
        public bool Visiting;
        public bool Swept;
        public byte SweepCount;

        /// <summary>F3 parte E: la última respuesta a un pedido del grupo (cuántos van, cuál fue y cómo salió).</summary>
        public ushort CrewRequestsSeen;
        public CrewRequestKind LastCrewRequest;
        public Litoral.Simulation.Groups.CrewRefusal LastCrewRefusal;
    }
}
