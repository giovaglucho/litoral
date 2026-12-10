using System.Collections.Generic;
using Litoral.Simulation.Groups;

namespace Litoral.Net
{
    /// <summary>F3 parte E: lo que una ventana sabe de su fama, su grupo y su visita (mensaje <see cref="MessageType.Crew"/>).</summary>
    public sealed class CrewView
    {
        /// <summary>Nivel de fama (1 a 5), avance hacia el próximo (0 a 1) y cuántas veces subió (cambia: subió).</summary>
        public int FameLevel = 1;
        public float FameProgress;
        public int LevelUps;

        /// <summary>Con cuántos arrancó la fama (1 solo, 2 pareja, 3 grupo).</summary>
        public int FameGroupSize = 1;

        /// <summary>Los del grupo (él incluido); vacío si juega solo.</summary>
        public readonly List<byte> Members = new List<byte>();

        /// <summary>Quién lo invitó y cuánto le queda (0: nadie); a quién invitó él (0: a nadie).</summary>
        public byte InviteFrom;
        public float InviteLeft;
        public byte InvitedTo;

        /// <summary>Respuesta a los pedidos: cuántos se atendieron, el último y cómo salió.</summary>
        public ushort RequestsSeen;
        public CrewRequestKind LastRequest;
        public CrewRefusal LastRefusal;

        /// <summary>
        /// Segundos de visita que le quedan y la visita entera; si está de visita (en la Ciudad, fuera del Parador); cuántas
        /// veces lo barrió el rastrillaje.
        /// </summary>
        public int VisitLeft;
        public int VisitSeconds;
        public int VisitWarnSeconds;
        public bool InCity;
        public int SweepCount;

        /// <summary>Los que están en otro grupo (no se los puede invitar).</summary>
        public readonly List<byte> Grouped = new List<byte>();

        public int GroupSize => Members.Count < 1 ? 1 : Members.Count;

        /// <summary>Lo último de la visita, en rojo y con segundos (un quinto del aviso: con el aviso de 5 min, el último minuto).</summary>
        public int LastSeconds => VisitWarnSeconds / 5;

        public bool InGroup(byte id) => Members.Count > 1 && Members.Contains(id);
    }
}
