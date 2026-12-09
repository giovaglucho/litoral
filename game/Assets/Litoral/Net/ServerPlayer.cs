using Litoral.Simulation.Characters;

namespace Litoral.Net
{
    /// <summary>Un jugador del lado del servidor: su personaje, su cuerpo para los choques y qué controles ya se procesaron.</summary>
    public sealed class ServerPlayer
    {
        public byte Id;
        public CharacterState State;
        public ICharacterCollision Collision;

        /// <summary>Número del último control procesado (0 = ninguno todavía).</summary>
        public uint LastInput;

        /// <summary>Cuenta de saltos, para que los clientes lo vean saltar aunque se pierda una foto.</summary>
        public byte Jumps;

        /// <summary>Cuántos controles más puede procesar ya (se recarga con el tiempo; tope por segundo).</summary>
        public float Budget;

        /// <summary>Controles que nunca llegaron (se perdieron más que los que trae la redundancia).</summary>
        public int LostInputs;
    }
}
