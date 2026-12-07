using Litoral.Client.Characters;
using Litoral.Simulation.Robbery;
using UnityEngine;

namespace Litoral.Client.Robo
{
    /// <summary>Marcas de la escena que dicen dónde está cada cosa del local.</summary>
    public sealed class KioskSite : MonoBehaviour
    {
        public Transform Door;
        public Transform InsideMin;
        public Transform InsideMax;
        public Transform Panel;
        public Transform Register;
        public Transform Employee;
        public Transform PoliceSpawn;

        public KioskLayout ToLayout() => new KioskLayout
        {
            Door = Door.position.ToSimulation(),
            InsideMin = InsideMin.position.ToSimulation(),
            InsideMax = InsideMax.position.ToSimulation(),
            Panel = Panel.position.ToSimulation(),
            Register = Register.position.ToSimulation(),
            Employee = Employee.position.ToSimulation(),
            PoliceSpawn = PoliceSpawn.position.ToSimulation(),
        };
    }
}