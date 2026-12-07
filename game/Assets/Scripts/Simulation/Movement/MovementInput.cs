namespace Litoral.Simulation.Movement
{
    /// <summary>
    /// Lo que el jugador pide en un paso. La dirección ya viene en coordenadas del mundo
    /// (X/Z, plano horizontal); si su largo pasa de 1 se recorta.
    /// </summary>
    public readonly struct MovementInput
    {
        public MovementInput(float moveX, float moveZ, bool run, bool jump, bool crouch)
        {
            MoveX = moveX;
            MoveZ = moveZ;
            Run = run;
            Jump = jump;
            Crouch = crouch;
        }

        public float MoveX { get; }
        public float MoveZ { get; }
        public bool Run { get; }

        /// <summary>Se apretó saltar en este paso.</summary>
        public bool Jump { get; }

        /// <summary>Se mantiene apretado agacharse.</summary>
        public bool Crouch { get; }
    }
}
