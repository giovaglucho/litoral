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
    }
}
