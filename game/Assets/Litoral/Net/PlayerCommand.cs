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

        public PlayerCommand(CharacterInput input) : this() => Input = input;
    }
}
