namespace Litoral.Simulation.Parador
{
    /// <summary>Números de la ruleta del Parador (un solo cero). Los pagos incluyen lo apostado (×36 devuelve 36 veces).</summary>
    public sealed class RouletteTuning
    {
        public int StraightPayout;
        public int DozenPayout;
        /// <summary>Color, par/impar y mitad.</summary>
        public int EvenMoneyPayout;
        /// <summary>s con las apuestas abiertas en cada tirada (con cuenta regresiva).</summary>
        public float BettingSeconds;
        /// <summary>s que gira la rueda antes de pagar.</summary>
        public float SpinSeconds;
        /// <summary>$ ganados a partir de los cuales sale el cartel grande.</summary>
        public int BigWin;
    }
}
