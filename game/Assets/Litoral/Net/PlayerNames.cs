using System.Collections.Generic;
using System.Text;

namespace Litoral.Net
{
    /// <summary>Reglas del nombre con el que se entra: de 2 a 16 letras, números, espacios y algunos signos; sin repetir.</summary>
    public static class PlayerNames
    {
        public const int MaxLength = 16;

        /// <summary>El nombre limpio (o "Jugador" si no queda nada).</summary>
        public static string Clean(string name)
        {
            var text = new StringBuilder();
            bool space = false;
            foreach (char c in (name ?? "").Trim())
            {
                if (char.IsWhiteSpace(c))
                {
                    space = text.Length > 0;
                    continue;
                }
                if (!char.IsLetterOrDigit(c) && "-_.'".IndexOf(c) < 0) continue;
                if (space) text.Append(' ');
                space = false;
                text.Append(c);
                if (text.Length >= MaxLength) break;
            }
            string clean = text.ToString().Trim();
            return clean.Length >= 2 ? clean : "Jugador";
        }

        /// <summary>Si ya hay alguien con ese nombre, le agrega un número: "Juan", "Juan 2", "Juan 3"…</summary>
        public static string Unique(string name, IEnumerable<string> taken)
        {
            var used = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (string t in taken) used.Add(t);
            if (!used.Contains(name)) return name;
            for (int n = 2; ; n++)
            {
                string suffix = " " + n;
                string candidate = (name.Length + suffix.Length > MaxLength ? name.Substring(0, MaxLength - suffix.Length) : name) + suffix;
                if (!used.Contains(candidate)) return candidate;
            }
        }
    }
}
