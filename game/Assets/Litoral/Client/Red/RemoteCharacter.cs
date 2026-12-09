using Litoral.Client.Characters;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>Otro jugador visto por la red: se dibuja con el estado interpolado que le pasa <see cref="NetClientHost"/>.</summary>
    public sealed class RemoteCharacter : MonoBehaviour, ICharacterView
    {
        private readonly CharacterState state = new CharacterState { Grounded = true };
        private bool hasJumps;
        private byte jumps;
        private bool jumped;

        public byte Id { get; set; }
        public CharacterState State => state;
        public MovementTuning Tuning { get; set; }
        public bool JumpedSinceLastRead => jumped;
        public void ClearEvents() => jumped = false;

        /// <summary>Pone el estado del momento que toca dibujar. Devuelve true si en ese momento saltó.</summary>
        public bool Show(in PlayerSnapshot snapshot)
        {
            snapshot.ApplyTo(state);
            transform.SetPositionAndRotation(snapshot.Position.ToUnity(), Quaternion.Euler(0f, snapshot.FacingYaw, 0f));
            bool newJump = hasJumps && snapshot.Jumps != jumps;
            jumps = snapshot.Jumps;
            hasJumps = true;
            if (newJump) jumped = true;
            return newJump;
        }
    }
}
