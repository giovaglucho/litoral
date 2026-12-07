using System;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Robbery
{
    /// <summary>
    /// Policía IA simple: corre hacia el ladrón. Si el ladrón está adentro del local y el policía afuera
    /// (o al revés), primero va a la puerta. Devuelve la orden de movimiento como si fuera un jugador.
    /// </summary>
    public static class PoliceBrain
    {
        private const float DoorReachedDistance = 1.2f;

        public static CharacterInput Think(CharacterState officer, CharacterState thief, KioskLayout layout) =>
            Think(officer, thief, layout.IsInside, layout.Door);

        public static CharacterInput Think(CharacterState officer, CharacterState thief, Func<Vec3, bool> isInside, Vec3 door)
        {
            Vec3 target = thief.Position;
            bool thiefInside = isInside(thief.Position);
            bool officerInside = isInside(officer.Position);
            if (thiefInside != officerInside && (officer.Position - door).HorizontalLength > DoorReachedDistance)
            {
                target = door;
            }

            Vec3 toTarget = (target - officer.Position).Horizontal;
            if (toTarget.HorizontalLength < 0.05f) return new CharacterInput { LookYaw = officer.FacingYaw };
            // La orden es relativa a "la cámara": se usa el rumbo al objetivo y se pide avanzar.
            return new CharacterInput
            {
                LookYaw = Angles.HeadingOf(toTarget.X, toTarget.Z),
                MoveForward = 1f,
                Sprint = true,
            };
        }
    }
}
