using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Robbery
{
    /// <summary>
    /// Policía IA simple: corre hacia el ladrón. Si el ladrón está adentro del local y el policía afuera,
    /// primero va a la puerta. Devuelve la orden de movimiento como si fuera un jugador.
    /// </summary>
    public static class PoliceBrain
    {
        private const float DoorReachedDistance = 1.2f;

        public static CharacterInput Think(CharacterState officer, CharacterState thief, KioskLayout layout)
        {
            Vec3 target = thief.Position;
            bool thiefInside = layout.IsInside(thief.Position);
            bool officerInside = layout.IsInside(officer.Position);
            if (thiefInside != officerInside && (officer.Position - layout.Door).HorizontalLength > DoorReachedDistance)
            {
                target = layout.Door;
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