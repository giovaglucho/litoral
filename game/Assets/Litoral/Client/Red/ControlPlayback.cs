using System;
using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Net;
using Litoral.Simulation.Characters;
using UnityEngine;

namespace Litoral.Client.Red
{
    /// <summary>
    /// Títere que repite una grabación de controles (F2 parte D): tick por tick lo mismo que mandó la ventana que grabó
    /// (movimiento, pasamontañas, opción mantenida, viajes y pedidos de objetos). No decide nada. Al terminar se queda quieto.
    /// </summary>
    public sealed class ControlPlayback : Characters.ICharacterInputSource
    {
        private readonly ControlRecording recording;
        private readonly List<HeistRequest> pending = new List<HeistRequest>();
        private int index;
        private bool goToStart;

        public ControlPlayback(ControlRecording recording, string name)
        {
            this.recording = recording;
            Name = name;
        }

        public string Name { get; }

        public float Seconds => recording.Seconds;

        /// <summary>El viaje de un control grabado (o el lugar donde arrancó la grabación): lo hace el jugador.</summary>
        public Action<Vector3, float> Teleport { get; set; }

        public bool MaskHeld { get; private set; }
        public int HeldOption { get; private set; } = -1;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool Finished => index >= recording.Entries.Count;

        /// <summary>Arranca (después de la bienvenida): si apareció lejos de donde arrancó la grabación, primero viaja ahí.</summary>
        public void Begin(Vector3 spawn, float yaw)
        {
            index = 0;
            pending.Clear();
            pending.AddRange(recording.FirstRequests);
            Yaw = yaw;
            goToStart = recording.HasStart && (recording.Start.ToUnity() - spawn).sqrMagnitude > 0.09f;
        }

        /// <summary>Los pedidos de objetos de los controles ya repetidos (se mandan después de mandar el control).</summary>
        public List<HeistRequest> TakeRequests(List<HeistRequest> into)
        {
            into.Clear();
            into.AddRange(pending);
            pending.Clear();
            return into;
        }

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            if (goToStart)
            {
                goToStart = false;
                Yaw = recording.StartYaw;
                Teleport?.Invoke(recording.Start.ToUnity(), recording.StartYaw);
            }
            if (Finished)
            {
                MaskHeld = false;
                HeldOption = -1;
                return new CharacterInput { LookYaw = Yaw, LookPitch = Pitch };
            }
            ControlRecording.Entry entry = recording.Entries[index++];
            PlayerCommand command = entry.Command;
            if (command.Teleport) Teleport?.Invoke(command.TeleportPosition.ToUnity(), command.TeleportYaw);
            MaskHeld = command.MaskHeld;
            HeldOption = command.HeldOption;
            Yaw = command.Input.LookYaw;
            Pitch = command.Input.LookPitch;
            pending.AddRange(entry.Requests);
            return command.Input;
        }
    }
}
