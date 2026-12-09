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
        private CityPass pass;

        /// <summary>Tipo de cruce y nombre del Paso.</summary>
        public event Action<PassCrossingKind, string> Crossed;

        public bool InCity => watcher != null && watcher.InCity;

        /// <summary>El paso que vigila (el servidor lo usa para llevar el rol de cada jugador).</summary>
        public CityPass Pass
        {
            get
            {
                EnsureWatcher();
                return pass;
            }
        }
        public PassCrossingKind LastCrossing { get; private set; }
        public float LastCrossingTime { get; private set; } = -100f;
        public string LastPassName => watcher?.LastPass?.Name ?? passName;

        private void Start() => EnsureWatcher();

        private void EnsureWatcher()
        {
            if (watcher != null) return;
            pass = new CityPass(passName, lineStart.position.ToSimulation(), lineEnd.position.ToSimulation(),
                outsidePoint.position.ToSimulation());
            var start = player.transform.position.ToSimulation();
            watcher = new PassWatcher(new[] { pass }, start, inCity: !pass.IsOutside(start));
        }

        private void LateUpdate()
        {
            EnsureWatcher();
            PassCrossingKind kind = watcher.Update(player.transform.position.ToSimulation());
            if (kind != PassCrossingKind.None) Raise(kind);
        }

        /// <summary>
        /// El jugador apareció en otro lado sin caminar (reaparecer, demo): se recalcula de qué lado está y,
        /// si cambió, se avisa como un cruce del Paso.
        /// </summary>
        public void Teleport(Vector3 position)
        {
            EnsureWatcher();
            bool wasInCity = watcher.InCity;
            var point = position.ToSimulation();
            bool inCity = !pass.IsOutside(point);
            watcher.Teleport(point, inCity);
            if (inCity != wasInCity) Raise(inCity ? PassCrossingKind.EnteredCity : PassCrossingKind.LeftCity);
        }

        /// <summary>
        /// El jugador apareció lejos del Paso (el Parador, un viaje): se dice de qué lado queda, sin avisar un cruce.
        /// Hace falta porque la línea del Paso no sirve para lugares que no están junto a ella.
        /// </summary>
        public void Teleport(Vector3 position, bool inCity)
        {
            EnsureWatcher();
            watcher.Teleport(position.ToSimulation(), inCity);
        }

        private void Raise(PassCrossingKind kind)
        {
            LastCrossing = kind;
            LastCrossingTime = Time.time;
            Crossed?.Invoke(kind, passName);
        }
    }
}
