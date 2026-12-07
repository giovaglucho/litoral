using Litoral.Simulation.Characters;

namespace Litoral.Client.Characters
{
    /// <summary>Lo que la animación necesita saber de un personaje (jugador o manejado por la IA).</summary>
    public interface ICharacterView
    {
        CharacterState State { get; }
        MovementTuning Tuning { get; }
        bool JumpedSinceLastRead { get; }
        void ClearEvents();
    }
}