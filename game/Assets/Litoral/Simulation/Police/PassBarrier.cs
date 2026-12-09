using System;
using System.Collections.Generic;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.World;

namespace Litoral.Simulation.Police
{
    /// <summary>
    /// F3 parte D: la barrera de un Paso (GDD §4 "Patrullar" y §5 "Cerco en la salida"). Un policía la baja un rato
    /// desde el poste; baja, los ladrones no cruzan la línea del Paso (chocan con ella como con otro jugador: una fila de
    /// postes invisibles). Vecinos y policías pasan. Después hay que esperar para volver a bajarla.
    /// </summary>
    public sealed class PassBarrier
    {
        /// <summary>m entre los postes invisibles (menos que dos cuerpos: no se pasa entre dos).</summary>
        public const float Spacing = 0.8f;

        private readonly List<Vec3> posts = new List<Vec3>();

        /// <param name="post">Dónde está el poste (donde se para el policía para bajarla).</param>
        /// <param name="a">Un extremo de la línea que cierra.</param>
        /// <param name="b">El otro extremo.</param>
        public PassBarrier(string name, Vec3 post, Vec3 a, Vec3 b)
        {
            Name = name;
            Post = post;
            A = a;
            B = b;
            float length = (b - a).HorizontalLength;
            int count = Math.Max(2, (int)Math.Ceiling(length / Spacing) + 1);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                posts.Add(new Vec3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t));
            }
        }

        /// <summary>
        /// La barrera de un Paso: cierra su línea y el poste queda del lado de la Ciudad, junto al extremo A
        /// (<paramref name="along"/> m hacia B y <paramref name="inward"/> m hacia adentro).
        /// </summary>
        public static PassBarrier ForPass(CityPass pass, float along, float inward)
        {
            Vec3 ab = pass.B - pass.A;
            float length = ab.HorizontalLength;
            var dir = new Vec3(ab.X / length, 0f, ab.Z / length);
            var normal = new Vec3(-dir.Z, 0f, dir.X);
            Vec3 probe = pass.A + dir * (length / 2f) + normal;
            if (pass.IsOutside(probe)) normal = new Vec3(-normal.X, 0f, -normal.Z);
            Vec3 post = pass.A + dir * along + normal * inward;
            return new PassBarrier(pass.Name, post, pass.A, pass.B);
        }

        public string Name { get; }
        public Vec3 Post { get; }
        public Vec3 A { get; }
        public Vec3 B { get; }

        /// <summary>Los postes invisibles de la línea (para los choques).</summary>
        public IReadOnlyList<Vec3> Posts => posts;

        /// <summary>Segundos que le quedan baja (0: arriba).</summary>
        public float DownLeft { get; private set; }

        /// <summary>Segundos hasta poder volver a bajarla (cuenta desde que sube).</summary>
        public float CooldownLeft { get; private set; }

        public bool Down => DownLeft > 0f;

        /// <summary>Quién la bajó (para el registro).</summary>
        public string LoweredBy { get; private set; } = "";

        public bool Near(Vec3 position, PoliceTuning tuning) => (position - Post).HorizontalLength <= tuning.BarrierDistance;

        /// <summary>Un policía la quiere bajar.</summary>
        public PoliceRefusal Lower(bool onDuty, Vec3 position, string who, PoliceTuning tuning)
        {
            if (!onDuty) return PoliceRefusal.NotOnDuty;
            if (!Near(position, tuning)) return PoliceRefusal.BarrierFar;
            if (Down || CooldownLeft > 0f) return PoliceRefusal.BarrierWait;
            DownLeft = tuning.BarrierSeconds;
            CooldownLeft = 0f;
            LoweredBy = who ?? "";
            return PoliceRefusal.None;
        }

        /// <summary>Corre el tiempo. Devuelve true en el tick en que sube.</summary>
        public bool Tick(float deltaTime, PoliceTuning tuning)
        {
            if (Down)
            {
                DownLeft = Math.Max(0f, DownLeft - deltaTime);
                if (Down) return false;
                CooldownLeft = tuning.BarrierCooldown;
                return true;
            }
            CooldownLeft = Math.Max(0f, CooldownLeft - deltaTime);
            return false;
        }

        /// <summary>Baja, la línea choca como una fila de jugadores quietos (solo para los ladrones: eso lo decide quien llama).</summary>
        public void AddTo(CrowdCollision crowd, float height = 2.5f)
        {
            if (!Down) return;
            for (int i = 0; i < posts.Count; i++) crowd.AddOther(posts[i], height, 1000 + i);
        }

        /// <summary>Lo que se ve en una ventana (copia del servidor).</summary>
        public void Mirror(float downLeft, float cooldownLeft)
        {
            DownLeft = Math.Max(0f, downLeft);
            CooldownLeft = Math.Max(0f, cooldownLeft);
        }
    }
}
