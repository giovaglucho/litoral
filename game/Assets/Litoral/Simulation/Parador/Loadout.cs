namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// Equipo comprado que no se pierde al caer preso (la mochila comprada sigue siendo la misma; se pierde lo que lleva).
    /// El tamaño de la mochila lo guarda la propia mochila.
    /// </summary>
    public sealed class Loadout
    {
        public bool Lockpicks { get; internal set; }
    }
}
