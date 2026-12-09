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

        [Header("El arresto (F3 parte C)")]
        [Tooltip("m: a cuánto, de centro a centro, se esposa, se reduce o se corta un arresto")] public float ReachDistance;
        [Tooltip("Segundos manteniendo E para esposar a un rendido")] public float CuffSeconds;
        [Tooltip("Segundos manteniendo E, pegado, para reducir al que no se rinde")] public float ReduceSeconds;
        [Tooltip("Segundos que el esposado espera la entrega (otro ladrón puede cortar el arresto)")] public float HandoverSeconds;
        [Tooltip("Segundos manteniendo E para cortarle el arresto a otro")] public float CutSeconds;
        [Tooltip("m: a cuánto se escucha el \"¡rendite!\"")] public float OrderRange;
        [Tooltip("Segundos que dura la orden de rendirse (el bono del arresto)")] public float OrderSeconds;
        [Tooltip("Lo que suma la orden al pago del arresto (0,2 = +20 %)")] public float OrderBonus;
        [Tooltip("Segundos entre dos \"¡rendite!\" del mismo policía")] public float OrderCooldown;
        [Tooltip("Pago de un arresto: al azar entre mínimo y máximo")] public int ArrestPayMin;
        public int ArrestPayMax;
        [Tooltip("Pago por secuestrar la mochila de un ladrón (si llevaba algo)")] public int SeizePay;

        [Header("Coima, refuerzo y barrera (F3 parte D)")]
        [Tooltip("Coima: de a cuánto se ofrece")] public int BribeStep;
        [Tooltip("Coima: lo máximo que se puede ofrecer")] public int BribeMax;
        [Tooltip("Segundos que tiene el policía para contestar (mientras, la entrega se frena)")] public float BribeAnswerSeconds;
        [Tooltip("Ofertas de coima por arresto (la segunda, más alta)")] public int BribeOffers;
        [Tooltip("La Ciudad pide refuerzos con menos de estos policías de turno y una alarma en el mapa")] public int ReinforceBelow;
        [Tooltip("Lo que cobra de más quien responde el refuerzo (0,25 = +25 %)")] public float ReinforceBonus;
        [Tooltip("Minutos que dura el bono del refuerzo")] public float ReinforceMinutes;
        [Tooltip("m: a cuánto del poste se baja la barrera del Paso")] public float BarrierDistance;
        [Tooltip("Segundos que la barrera queda baja")] public float BarrierSeconds;
        [Tooltip("Segundos de espera para volver a bajarla (desde que sube)")] public float BarrierCooldown;

        [Tooltip("Versión de los datos (el generador completa lo que falta)")] public int Version;

        public PoliceTuning ToTuning() => new PoliceTuning
        {
            Slots = Slots,
            DeskDistance = DeskDistance,
            BagWidth = BagWidth,
            BagHeight = BagHeight,
            ShiftCap = ShiftCap,
            AlarmMarkMinutes = AlarmMarkMinutes,
            ReachDistance = ReachDistance,
            CuffSeconds = CuffSeconds,
            ReduceSeconds = ReduceSeconds,
            HandoverSeconds = HandoverSeconds,
            CutSeconds = CutSeconds,
            OrderRange = OrderRange,
            OrderSeconds = OrderSeconds,
            OrderBonus = OrderBonus,
            OrderCooldown = OrderCooldown,
            ArrestPayMin = ArrestPayMin,
            ArrestPayMax = ArrestPayMax,
            SeizePay = SeizePay,
            BribeStep = BribeStep,
            BribeMax = BribeMax,
            BribeAnswerSeconds = BribeAnswerSeconds,
            BribeOffers = BribeOffers,
            ReinforceBelow = ReinforceBelow,
            ReinforceBonus = ReinforceBonus,
            ReinforceMinutes = ReinforceMinutes,
            BarrierDistance = BarrierDistance,
            BarrierSeconds = BarrierSeconds,
            BarrierCooldown = BarrierCooldown,
        };
    }
}
