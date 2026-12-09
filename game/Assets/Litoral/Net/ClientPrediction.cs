using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Predicción del propio movimiento (F1): el cliente se mueve al instante con sus controles y guarda cada uno con el
    /// resultado. Cuando el servidor dice dónde quedó después del control N, se compara con lo que se había predicho; si no
    /// coincide, se pone el estado del servidor y se vuelven a aplicar los controles posteriores a N.
    /// </summary>
    public sealed class ClientPrediction
    {
        private struct Entry
        {
            public uint Seq;
            public PlayerCommand Command;
            public Vec3 Position;
            public Stance Stance;
        }

        private readonly List<Entry> history = new List<Entry>();
        private readonly List<PlayerCommand> recent = new List<PlayerCommand>();
        private uint nextSeq = 1;

        /// <summary>Error (m) a partir del cual se corrige.</summary>
        public float Tolerance { get; set; } = 0.01f;

        public int Corrections { get; private set; }
        public float LastError { get; private set; }
        public float MaxError { get; private set; }

        /// <summary>Controles guardados que el servidor todavía no confirmó.</summary>
        public int Pending => history.Count;

        public uint Newest => nextSeq - 1;

        public void Reset()
        {
            history.Clear();
            nextSeq = 1;
        }

        /// <summary>Guarda el control de este tick y dónde quedó el personaje. Devuelve su número.</summary>
        public uint Record(in CharacterInput input, CharacterState after) => Record(new PlayerCommand(input), after);

        /// <summary>Guarda lo que se mandó en este tick y dónde quedó el personaje. Devuelve su número.</summary>
        public uint Record(in PlayerCommand command, CharacterState after)
        {
            uint seq = nextSeq++;
            history.Add(new Entry { Seq = seq, Command = command, Position = after.Position, Stance = after.Stance });
            if (history.Count > 300) history.RemoveAt(0); // 10 s sin respuesta: lo viejo ya no sirve
            return seq;
        }

        /// <summary>Los últimos <paramref name="count"/> controles, del más nuevo al más viejo (lo que se manda).</summary>
        public IReadOnlyList<PlayerCommand> Recent(int count)
        {
            recent.Clear();
            for (int i = history.Count - 1; i >= 0 && recent.Count < count; i--) recent.Add(history[i].Command);
            return recent;
        }

        /// <summary>
        /// Llegó del servidor el estado propio. Devuelve true si hubo que corregir; <paramref name="step"/> vuelve a
        /// aplicar un control sobre <paramref name="state"/> (con los choques del cliente).
        /// </summary>
        /// <remarks>Si el estado se reemplaza al repetir (un viaje), <paramref name="current"/> devuelve el estado de ahora.</remarks>
        public bool Reconcile(in PlayerSnapshot server, CharacterState state, Action<PlayerCommand> step,
            Func<CharacterState> current = null)
        {
            if (server.LastInput == 0) return false;
            uint confirmed = server.LastInput;
            int index = history.FindIndex(e => e.Seq == confirmed);
            if (index < 0) return false; // ya confirmado (foto vieja) o anterior a lo guardado
            Entry predicted = history[index];
            history.RemoveRange(0, index + 1);
            Vec3 diff = predicted.Position - server.Position;
            LastError = diff.Length;
            bool wrong = LastError > Tolerance || predicted.Stance != server.Stance;
            if (!wrong) return false;

            MaxError = Math.Max(MaxError, LastError);
            Corrections++;
            server.ApplyTo(state);
            for (int i = 0; i < history.Count; i++)
            {
                step(history[i].Command);
                CharacterState now = current != null ? current() : state;
                Entry e = history[i];
                e.Position = now.Position;
                e.Stance = now.Stance;
                history[i] = e;
            }
            return true;
        }
    }
}
