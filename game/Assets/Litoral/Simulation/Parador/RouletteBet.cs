using System;

namespace Litoral.Simulation.Parador
{
    /// <summary>Un lugar del tablero: el tipo de apuesta y, si es un pleno, el número.</summary>
    public readonly struct RouletteBet : IEquatable<RouletteBet>
    {
        public RouletteBet(RouletteBetKind kind, int number = 0)
        {
            Kind = kind;
            Number = kind == RouletteBetKind.Straight ? number : 0;
        }

        public RouletteBetKind Kind { get; }
        public int Number { get; }

        public static RouletteBet On(int number) => new RouletteBet(RouletteBetKind.Straight, number);

        public bool Equals(RouletteBet other) => Kind == other.Kind && Number == other.Number;
        public override bool Equals(object obj) => obj is RouletteBet other && Equals(other);
        public override int GetHashCode() => (int)Kind * 64 + Number;
    }
}
