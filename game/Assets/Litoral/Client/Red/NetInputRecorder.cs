using Litoral.Net;
using Litoral.Simulation.Characters;

namespace Litoral.Client.Red
{
    /// <summary>
    /// Envuelve la fuente de órdenes del jugador (teclado o títere): redondea cada orden como va a viajar, así el cliente
    /// predice con lo mismo que recibe el servidor, y la deja anotada para guardarla y mandarla después del tick.
    /// Hasta que llega la bienvenida del servidor, el personaje se queda quieto.
    /// </summary>
    public sealed class NetInputRecorder : Characters.ICharacterInputSource
    {
        private readonly Characters.ICharacterInputSource inner;

        public NetInputRecorder(Characters.ICharacterInputSource inner) => this.inner = inner;

        public bool Enabled { get; set; }

        /// <summary>F3 parte C: no se puede mover (manos arriba, esposado, el parte): solo mira, igual que en el servidor.</summary>
        public System.Func<bool> Frozen { get; set; }

        /// <summary>Hay una orden de este tick esperando ser guardada y mandada.</summary>
        public bool HasCommand { get; private set; }

        public CharacterInput Command { get; private set; }

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (!Enabled) return new CharacterInput { LookYaw = state.FacingYaw };
            CharacterInput raw = inner != null ? inner.NextTick(state, lookYaw, lookPitch) : new CharacterInput { LookYaw = lookYaw };
            Command = InputCodec.Quantize(raw);
            if (Frozen != null && Frozen()) Command = PlayerCommand.Frozen(Command);
            HasCommand = true;
            return Command;
        }

        public CharacterInput Take()
        {
            HasCommand = false;
            return Command;
        }
    }
}
