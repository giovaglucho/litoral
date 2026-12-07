using Litoral.Simulation.Characters;

namespace Litoral.Client.Characters
{
    /// <summary>De dónde salen las órdenes del personaje (teclado y mouse, o la demo grabada).</summary>
    public interface ICharacterInputSource
    {
        /// <summary>Arma la orden de un tick. Las teclas "apretadas" se consumen.</summary>
        CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch);
    }
}
