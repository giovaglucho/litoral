using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Robbery
{
    /// <summary>Dónde está cada cosa del local (lo arma la escena).</summary>
    public sealed class KioskLayout
    {
        /// <summary>Punto en la vereda, frente a la puerta.</summary>
        public Vec3 Door;
        /// <summary>Esquinas del interior (caja alineada a los ejes).</summary>
        public Vec3 InsideMin;
        public Vec3 InsideMax;
        /// <summary>Dónde se para el ladrón para usar el panel de alarma (afuera).</summary>
        public Vec3 Panel;
        /// <summary>Dónde se para el ladrón para abrir la caja registradora.</summary>
        public Vec3 Register;
        public Vec3 Employee;
        /// <summary>Por dónde aparece el policía.</summary>
        public Vec3 PoliceSpawn;

        public bool IsInside(Vec3 p) =>
            p.X >= InsideMin.X && p.X <= InsideMax.X &&
            p.Z >= InsideMin.Z && p.Z <= InsideMax.Z &&
            p.Y >= InsideMin.Y - 0.5f && p.Y <= InsideMax.Y;
    }
}