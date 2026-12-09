using Litoral.Simulation.Custody;

namespace Litoral.Net
{
    /// <summary>F3 parte C: una novedad del arresto para un jugador (con su número, para no mostrarla dos veces).</summary>
    public sealed class ArrestNews
    {
        public ushort Number;
        public ArrestNewsKind Kind;

        /// <summary>El otro jugador (y, si hay, un tercero: quien cortó el arresto).</summary>
        public string Other = "";
        public string Other2 = "";

        /// <summary>Plata (lo cobrado) o una cuenta (cuántos escucharon).</summary>
        public int Amount;

        /// <summary>Cobró con el bono del "¡rendite!".</summary>
        public bool Bonus;

        /// <summary>El parte (solo en <see cref="ArrestNewsKind.Arrested"/>).</summary>
        public ArrestReport Report;
    }
}
