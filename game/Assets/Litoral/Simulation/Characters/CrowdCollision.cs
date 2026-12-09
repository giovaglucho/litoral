using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Characters
{
    /// <summary>
    /// F3 parte A: los jugadores chocan entre sí. Envuelve los choques con el mundo (<see cref="Inner"/>) y, antes de
    /// moverse, recorta el desplazamiento para no meterse en el cuerpo de otro (cilindros parados, vistos desde arriba):
    /// se frena de frente y resbala de costado. Si ya están encimados (aparecieron en el mismo lugar), deja separarse y
    /// los empuja un poco hacia afuera. Es igual en el servidor y en la predicción de cada ventana (sin la física del motor).
    /// </summary>
    public sealed class CrowdCollision : ICharacterCollision
    {
        /// <summary>Otro cuerpo: dónde tiene los pies, su altura y su número (para desempatar si están en el mismo punto).</summary>
        public readonly struct Body
        {
            public readonly Vec3 Feet;
            public readonly float Height;
            public readonly int Id;

            public Body(Vec3 feet, float height, int id)
            {
                Feet = feet;
                Height = height;
                Id = id;
            }
        }

        private const float Epsilon = 1e-4f;

        /// <summary>Qué parte de lo encimado se corrige en cada paso (para que se separen sin saltos).</summary>
        public const float PushOutFraction = 0.25f;

        /// <summary>
        /// Roce: si lo de costado es menos que esta parte de lo que empuja de frente, no resbala (dos que se empujan
        /// casi de frente se quedan cara a cara en vez de girar uno alrededor del otro). 0,3 ≈ 17°.
        /// </summary>
        public const float SlideMinRatio = 0.3f;

        private readonly List<Body> others = new List<Body>();

        public CrowdCollision(ICharacterCollision inner, float radius)
        {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
            Radius = radius;
        }

        public ICharacterCollision Inner { get; }

        /// <summary>Número de este jugador: si dos quedan en el mismo punto, el de número menor sale para un lado y el otro para el otro.</summary>
        public int SelfId { get; set; }

        /// <summary>Radio del cuerpo de cada jugador (todos iguales).</summary>
        public float Radius { get; }

        /// <summary>Cuántas veces este cuerpo se frenó contra otro (para medir).</summary>
        public int Blocks { get; private set; }

        public IReadOnlyList<Body> Others => others;

        public void ClearOthers() => others.Clear();

        public void AddOther(Vec3 feet, float height, int id = 0) => others.Add(new Body(feet, height, id));

        public CollisionResult Move(Vec3 from, Vec3 displacement, float height)
        {
            if (others.Count > 0) displacement = Clip(from, displacement, height);
            return Inner.Move(from, displacement, height);
        }

        public bool HasRoom(Vec3 feet, float height)
        {
            float minDistance = 2f * Radius - Epsilon;
            foreach (Body other in others)
            {
                if (!Overlap(feet, height, other)) continue;
                if ((feet - other.Feet).HorizontalLength < minDistance) return false;
            }
            return Inner.HasRoom(feet, height);
        }

        /// <summary>El desplazamiento que se puede hacer sin entrar en otro cuerpo.</summary>
        public Vec3 Clip(Vec3 from, Vec3 displacement, float height)
        {
            float minDistance = 2f * Radius;
            float dx = displacement.X;
            float dz = displacement.Z;
            bool blocked = false;
            foreach (Body other in others)
            {
                if (!Overlap(from, height, other)) continue;
                float ox = from.X - other.Feet.X;
                float oz = from.Z - other.Feet.Z;
                float distance = MathF.Sqrt(ox * ox + oz * oz);
                float tx = ox + dx;
                float tz = oz + dz;
                if (tx * tx + tz * tz >= minDistance * minDistance && distance >= minDistance) continue;

                // Normal: del otro hacia mí. Si están en el mismo punto, una fija que depende de quién es quién (cada uno
                // sale para su lado, igual en todas las ventanas).
                float nx, nz;
                if (distance > Epsilon)
                {
                    nx = ox / distance;
                    nz = oz / distance;
                }
                else
                {
                    nx = SelfId < other.Id ? -1f : 1f;
                    nz = 0f;
                }
                float along = dx * nx + dz * nz; // > 0: se aleja
                float gap = distance - minDistance; // > 0: todavía hay lugar
                // Puede acercarse hasta tocarlo, no más; si ya están encimados, no puede meterse más y se separa de a poco.
                float allowed = gap >= 0f ? -gap : -gap * PushOutFraction;
                if (gap < 0f) blocked = true;
                if (along >= allowed) continue;
                blocked = true;
                float sideX = dx - nx * along;
                float sideZ = dz - nz * along;
                bool slides = sideX * sideX + sideZ * sideZ >= SlideMinRatio * SlideMinRatio * along * along;
                // Lo de costado queda (resbala), salvo que empuje casi derecho.
                dx = nx * allowed + (slides ? sideX : 0f);
                dz = nz * allowed + (slides ? sideZ : 0f);
            }
            if (blocked) Blocks++;
            return new Vec3(dx, displacement.Y, dz);
        }

        private static bool Overlap(Vec3 feet, float height, in Body other) =>
            feet.Y < other.Feet.Y + other.Height && other.Feet.Y < feet.Y + height;
    }
}
