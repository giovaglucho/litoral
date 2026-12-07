using System;
using Litoral.Client.Characters;
using Litoral.Simulation.World;
using UnityEngine;

namespace Litoral.Client.Barrio
{
    /// <summary>
    /// Mira al jugador y avisa cuando cruza el Paso de salida (la línea marcada en la escena).
    /// Las reglas están en <see cref="PassWatcher"/>; acá solo se leen las marcas y la posición.
    /// </summary>
    public sealed class PassMonitor : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private string passName = "El Puente";
        [SerializeField] private Transform lineStart;
        [SerializeField] private Transform lineEnd;
        [SerializeField] private Transform outsidePoint;

        private PassWatcher watcher;

        /// <summary>Tipo de cruce y nombre del Paso.</summary>
        public event Action<PassCrossingKind, string> Crossed;

        public bool InCity => watcher != null && watcher.InCity;
        public PassCrossingKind LastCrossing { get; private set; }
        public float LastCrossingTime { get; private set; } = -100f;
        public string LastPassName => watcher?.LastPass?.Name ?? passName;

        private void Start()
        {
            var pass = new CityPass(passName, lineStart.position.ToSimulation(), lineEnd.position.ToSimulation(),
                outsidePoint.position.ToSimulation());
            var start = player.transform.position.ToSimulation();
            watcher = new PassWatcher(new[] { pass }, start, inCity: !pass.IsOutside(start));
        }

        private void LateUpdate()
        {
            PassCrossingKind kind = watcher.Update(player.transform.position.ToSimulation());
            if (kind == PassCrossingKind.None) return;
            LastCrossing = kind;
            LastCrossingTime = Time.time;
            Crossed?.Invoke(kind, watcher.LastPass.Name);
        }
    }
}
