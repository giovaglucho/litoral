using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Lo que manda un jugador en un tick (F2): los controles del movimiento, si mantiene la tecla del pasamontañas y, si
    /// en ese tick el juego lo llevó a otro lugar (un viaje del Parador), adónde. El servidor valida el lugar.
    /// </summary>
    public struct PlayerCommand
    {
        public CharacterInput Input;
        public bool MaskHeld;
        public bool Teleport;
        public Vec3 TeleportPosition;
        public float TeleportYaw;

        /// <summary>El viaje pasó antes del movimiento de este tick (si no, después). El servidor repite el mismo orden.</summary>
        public bool TeleportFirst;

        /// <summary>F2 parte C: la opción del menú junto al objeto que se mantiene (E), o -1 si ninguna.</summary>
        public sbyte HeldOption;

        /// <summary>
        /// F3 parte A: en qué momento del servidor veía la ventana a los demás cuando predijo este tick (en dieciseisavos
        /// de tick). El servidor resuelve el choque contra los otros ahí, donde este jugador los veía: así la predicción
        /// coincide aunque los otros se muevan. Viaja con los 16 bits de abajo; el servidor lo completa.
        /// </summary>
        public bool HasView;
        public uint ViewTime;

        public PlayerCommand(CharacterInput input) : this()
        {
            Input = input;
            HeldOption = -1;
        }
    }
}
