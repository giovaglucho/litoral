using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>Datos de diseño del turno de policía (asset editable en Assets/Litoral/Data/Policia).</summary>
    [CreateAssetMenu(menuName = "Litoral/Policía", fileName = "Policia")]
    public sealed class PoliceSettings : ScriptableObject
    {
        [Tooltip("Policías de turno a la vez en la Ciudad")] public int Slots;
        [Tooltip("m: a cuánto de la mesa de entradas se puede anotar o terminar el turno")] public float DeskDistance;
        [Tooltip("Bolso de la fuerza durante el turno (ancho × alto en casillas)")] public int BagWidth;
        public int BagHeight;
        [Tooltip("Tope de lo que se cobra por turno")] public int ShiftCap;
        [Tooltip("Minutos que una marca de alarma queda en el mapa de la policía")] public float AlarmMarkMinutes;
        [Tooltip("m: radio del círculo de una marca de alarma (el lugar está adentro, no en el centro)")] public float AlarmRadius;

        public PoliceTuning ToTuning() => new PoliceTuning
        {
            Slots = Slots,
            DeskDistance = DeskDistance,
            BagWidth = BagWidth,
            BagHeight = BagHeight,
            ShiftCap = ShiftCap,
            AlarmMarkMinutes = AlarmMarkMinutes,
        };
    }
}
