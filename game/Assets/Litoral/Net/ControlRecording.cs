using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LiteNetLib.Utils;
using Litoral.Simulation.Mathematics;

namespace Litoral.Net
{
    /// <summary>
    /// Grabación de controles (F2 parte D, "-grabar-controles"): lo que una ventana le mandó al servidor, tick por tick,
    /// para que un títere lo repita igual ("-titere archivo"). Texto, un renglón por cosa:
    /// el encabezado, "S x y z giro" (dónde apareció), "C ..." (el control de un tick, como viaja por la red, en base64:
    /// movimiento, pasamontañas, opción que se mantiene y viajes) y "R ..." (un pedido de objetos, que va después del
    /// control del tick en que se hizo).
    /// </summary>
    public sealed class ControlRecording
    {
        public const string Header = "# Litoral: grabación de controles v1";

        public sealed class Entry
        {
            public PlayerCommand Command;
            public readonly List<HeistRequest> Requests = new List<HeistRequest>();
        }

        public Vec3 Start;
        public float StartYaw;
        public bool HasStart;

        /// <summary>Pedidos hechos antes del primer control.</summary>
        public readonly List<HeistRequest> FirstRequests = new List<HeistRequest>();

        public readonly List<Entry> Entries = new List<Entry>();

        /// <summary>Duración en segundos a 30 controles por segundo.</summary>
        public float Seconds => Entries.Count / 30f;

        public static bool IsRecording(string text) => text != null && text.TrimStart('﻿').StartsWith(Header, StringComparison.Ordinal);

        public static void WriteHeader(TextWriter writer, Vec3 start, float yaw)
        {
            writer.WriteLine(Header);
            writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "S {0:0.###} {1:0.###} {2:0.###} {3:0.##}", start.X, start.Y, start.Z, yaw));
        }

        public static void WriteCommand(TextWriter writer, in PlayerCommand command)
        {
            var data = new NetDataWriter();
            InputCodec.Write(data, command);
            writer.WriteLine("C " + Convert.ToBase64String(data.Data, 0, data.Length));
        }

        public static void WriteRequest(TextWriter writer, in HeistRequest request)
        {
            var data = new NetDataWriter();
            request.Write(data);
            writer.WriteLine("R " + Convert.ToBase64String(data.Data, 0, data.Length));
        }

        /// <summary>Lee una grabación. Los renglones que no entiende (o cortados) los saltea.</summary>
        public static ControlRecording Parse(string text)
        {
            var recording = new ControlRecording();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim().TrimStart('﻿');
                if (line.Length < 2 || line[0] == '#') continue;
                string rest = line.Substring(2).Trim();
                switch (line[0])
                {
                    case 'S':
                        string[] parts = rest.Split(' ');
                        if (parts.Length < 4) break;
                        recording.Start = new Vec3(Number(parts[0]), Number(parts[1]), Number(parts[2]));
                        recording.StartYaw = Number(parts[3]);
                        recording.HasStart = true;
                        break;
                    case 'C':
                        if (TryBytes(rest, out byte[] command) && InputCodec.TryRead(new NetDataReader(command), out PlayerCommand c))
                            recording.Entries.Add(new Entry { Command = c });
                        break;
                    case 'R':
                        if (TryBytes(rest, out byte[] request) && HeistRequest.TryRead(new NetDataReader(request), out HeistRequest r))
                        {
                            if (recording.Entries.Count == 0) recording.FirstRequests.Add(r);
                            else recording.Entries[recording.Entries.Count - 1].Requests.Add(r);
                        }
                        break;
                }
            }
            return recording;
        }

        private static float Number(string text) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 0f;

        private static bool TryBytes(string base64, out byte[] bytes)
        {
            try
            {
                bytes = Convert.FromBase64String(base64);
                return true;
            }
            catch (FormatException)
            {
                bytes = null;
                return false;
            }
        }
    }
}
