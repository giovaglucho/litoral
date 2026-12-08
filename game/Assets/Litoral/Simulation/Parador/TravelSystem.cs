namespace Litoral.Simulation.Parador
{
    /// <summary>
    /// El viaje entre lugares (como en el género: salir, elegir el destino y una carga corta). A la mitad se mueve al
    /// jugador; al final se destapa la pantalla. No se puede empezar otro mientras dura.
    /// </summary>
    public static class TravelSystem
    {
        public static bool Start(TravelState state, TravelDestination destination, ParadorTuning tuning)
        {
            if (state.Active) return false;
            state.Active = true;
            state.Destination = destination;
            state.Elapsed = 0f;
            state.Duration = tuning.TravelSeconds > 0f ? tuning.TravelSeconds : 0f;
            state.Teleported = false;
            return true;
        }

        public static TravelEvent Tick(TravelState state, float deltaTime)
        {
            if (!state.Active) return TravelEvent.None;
            state.Elapsed += deltaTime;
            if (!state.Teleported && state.Elapsed >= state.Duration * 0.5f)
            {
                state.Teleported = true;
                return TravelEvent.Teleport;
            }
            if (state.Teleported && state.Elapsed >= state.Duration)
            {
                state.Active = false;
                return TravelEvent.Arrived;
            }
            return TravelEvent.None;
        }
    }
}
